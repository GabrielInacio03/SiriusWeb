using RabbitMQ.Client;
using MongoDB.Driver;
using Sirius;
using Sirius.Domain;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;

record Entry(string Id,string Tenant,string Phone,string Text,bool Outgoing,DateTime At,string Status);
record Session(string Id,bool Human);
class Store
{
    readonly IMongoDatabase db=new MongoClient(Config.Get("MONGO")).GetDatabase("sirius");
    public IMongoCollection<Entry> History=>db.GetCollection<Entry>("messages");
    public IMongoCollection<Session> Sessions=>db.GetCollection<Session>("sessions");
}
sealed class Bus(IChannel channel)
{
    readonly SemaphoreSlim gate=new(1);
    public static string Queue(bool outgoing,int shard)=>$"wa.{(outgoing?"out":"in")}.v1.{shard}";
    public static async Task<Bus> Open(IConnection connection)
    {
        var ch=await connection.CreateChannelAsync(new CreateChannelOptions(true,true));
        await ch.QueueDeclareAsync("wa.failed",true,false,false);
        foreach(bool outgoing in new[]{false,true})
        for(int i=0;i<4;i++)
            await ch.QueueDeclareAsync(Queue(outgoing,i),true,false,false,new Dictionary<string,object?>{
                ["x-queue-type"]="quorum",["x-single-active-consumer"]=true,
                ["x-dead-letter-exchange"]="",["x-dead-letter-routing-key"]="wa.failed",["x-delivery-limit"]=5});
        return new Bus(ch);
    }
    public async Task Publish(Job job)
    {
        var shard=SHA256.HashData(Encoding.UTF8.GetBytes(job.Tenant+":"+job.Phone))[0]%4;
        await gate.WaitAsync();
        try{
            await channel.BasicPublishAsync("",Queue(job.Outgoing,shard),true,
                new BasicProperties{Persistent=true,MessageId=job.Id},JsonSerializer.SerializeToUtf8Bytes(job));
        } finally{gate.Release();}
    }
}
