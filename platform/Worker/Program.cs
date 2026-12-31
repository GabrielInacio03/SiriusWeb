using System.Diagnostics;
using System.Diagnostics.Metrics;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using MongoDB.Driver;
using Sirius;
using Sirius.Domain;
using Sirius.Application;
using Sirius.Infrastructure;
using System.Text.Json;

var host=Host.CreateApplicationBuilder(args).Build();
await using var connection=await new ConnectionFactory{Uri=new Uri(Config.Get("AMQP"))}.CreateConnectionAsync();
var bus=await Bus.Open(connection);
var store=new Store();
var http=new HttpClient{Timeout=TimeSpan.FromSeconds(12)};
var management=new HttpClient{BaseAddress=new Uri(Config.Get("MANAGEMENT")),Timeout=TimeSpan.FromSeconds(5)};
management.DefaultRequestHeaders.Add("X-Service",Config.Get("SERVICE_KEY"));
var decide=new DecideReply(new Assistant(http));
bool outgoing=Config.Get("ROLE")=="out";
using var meter = new Meter("Sirius.Worker");
var duration = meter.CreateHistogram<double>("sirius.job.duration", "s");
foreach(var shard in Config.Get("SHARDS").Split(',').Select(int.Parse)){
    var ch=await connection.CreateChannelAsync();
    await ch.BasicQosAsync(0,8,false);
    var consumer=new AsyncEventingBasicConsumer(ch);
    consumer.ReceivedAsync+=async(_,delivery)=>{
        var started = Stopwatch.GetTimestamp();
        var outcome = "failed";
        try{
            var job=JsonSerializer.Deserialize<Job>(delivery.Body.Span)!;
            if(job.Tenant!=Config.Tenant||job.Outgoing!=outgoing)throw new JsonException();
            await Process(job);
            await ch.BasicAckAsync(delivery.DeliveryTag,false);
            outcome = "acked";
        }catch(Exception ex){
            Console.Error.WriteLine($"Falha no processamento: {ex.GetType().Name}");

            await ch.BasicNackAsync(delivery.DeliveryTag,false,false);
        } finally {
            var tags = new TagList {
                { "direction", outgoing ? "out" : "in" },
                { "shard", shard },
                { "outcome", outcome }
            };
            duration.Record(Stopwatch.GetElapsedTime(started).TotalSeconds, tags);
        }
    };
    await ch.BasicConsumeAsync(Bus.Queue(outgoing,shard),false,consumer);
}
await host.RunAsync();

async Task Process(Job job)
{
    var id=job.Tenant+":"+job.Id;
    var history=store.History;
    var entry=await history.Find(x=>x.Id==id).FirstOrDefaultAsync();
    if(entry is null)
        await history.InsertOneAsync(new(id,job.Tenant,job.Phone,job.Text,outgoing,DateTime.UtcNow,"pending"));
    else if(entry.Status!="pending")return;
    var key=job.Tenant+":"+job.Phone;
    var status="received";
    if(outgoing){
        status="simulated";
        if(job.Id.StartsWith("bot:") && await store.Sessions.Find(x=>x.Id==key && x.Human).AnyAsync())status="cancelled";
        else if(Environment.GetEnvironmentVariable("SEND_LIVE")=="true"){
            using var req=new HttpRequestMessage(HttpMethod.Post,"https://api.gupshup.io/wa/api/v1/msg");
            req.Headers.Add("apikey",Config.Get("GS_KEY"));
            req.Content=new FormUrlEncodedContent(new Dictionary<string,string>{
                ["channel"]="whatsapp",["source"]=Config.Get("GS_NUMBER"),["destination"]=job.Phone,
                ["src.name"]=Config.Get("GS_APP"),["message"]=JsonSerializer.Serialize(new{type="text",text=job.Text})});
            using var res=await http.SendAsync(req);
            res.EnsureSuccessStatusCode();
            using var json=JsonDocument.Parse(await res.Content.ReadAsStringAsync());
            if(json.RootElement.GetProperty("status").GetString()!="submitted")throw new InvalidOperationException();
            status="submitted";
        }
    }else{
        var command=job.Text.Trim().ToLowerInvariant();
        if(command is "atendente" or "bot")
            await store.Sessions.ReplaceOneAsync(x=>x.Id==key,new(key,command=="atendente"),new ReplaceOptions{IsUpsert=true});
        if(!await store.Sessions.Find(x=>x.Id==key && x.Human).AnyAsync()){
            var flow=await management.GetFromJsonAsync<Flow>("flow");
            if(await decide.Execute(flow,job.Text,false) is {} answer)
                await bus.Publish(new(job.Tenant,"bot:"+job.Id,job.Phone,answer,true));
        }
    }
    await history.UpdateOneAsync(x=>x.Id==id,Builders<Entry>.Update.Set(x=>x.Status,status));
}
