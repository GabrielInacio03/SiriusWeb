using Sirius;
using Sirius.Domain;
using RabbitMQ.Client;
using MongoDB.Driver;
using System.Text.RegularExpressions;

var builder=WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(o=>o.Limits.MaxRequestBodySize=65536);
var app=builder.Build();
await using var connection=await new ConnectionFactory{Uri=new Uri(Config.Get("AMQP"))}.CreateConnectionAsync();
var bus=await Bus.Open(connection);
var store=new Store();
var tenant=Config.Tenant;
await store.History.Indexes.CreateOneAsync(new CreateIndexModel<Entry>(Builders<Entry>.IndexKeys.Ascending(x=>x.Tenant).Descending(x=>x.At)));
await store.History.Indexes.CreateOneAsync(new CreateIndexModel<Entry>(
    Builders<Entry>.IndexKeys.Ascending(x=>x.Tenant).Ascending(x=>x.Phone).Ascending(x=>x.Outgoing)));
app.Use(async(ctx,next)=>{
    bool hook=ctx.Request.Path=="/hook";
    if(!Config.Matches(ctx.Request.Headers[hook?"X-Webhook-Token":"X-Service"],hook?"HOOK_KEY":"SERVICE_KEY")){
        ctx.Response.StatusCode=401; return;
    }
    await next();
});
bool Valid(string? phone)=>phone!=null && Regex.IsMatch(phone,@"^[0-9]{8,15}\z");
app.MapPost("/hook",async(Envelope e)=>{
    if(e.App!=Config.Get("GS_APP")) return Results.StatusCode(403);
    if(e.Type!="message" || e.Payload?.Type!="text") return Results.NoContent();
    var m=e.Payload;
    if(!Valid(m.Source)||m.Id is not {Length:>0 and <=200} || m.Payload?.Text is not {Length:>0 and <=4096})return Results.BadRequest();
    await bus.Publish(new(tenant,"in:"+m.Id,m.Source,m.Payload.Text));
    return Results.Ok();
});
app.MapGet("/messages",async()=>await store.History.Find(x=>x.Tenant==tenant).SortByDescending(x=>x.At).Limit(100).ToListAsync());
app.MapPost("/reply",async(Reply r)=>{
    if(!Valid(r.Phone)||r.Text is not {Length:>0 and <=1000})return Results.BadRequest();
    var id=tenant+":"+r.Phone;
    if(!await store.History.Find(x=>x.Tenant==tenant && x.Phone==r.Phone && !x.Outgoing).AnyAsync()) return Results.NotFound();
    await store.Sessions.ReplaceOneAsync(x=>x.Id==id,new(id,true),new ReplaceOptions{IsUpsert=true});
    await bus.Publish(new(tenant,"agent:"+Guid.NewGuid(),r.Phone,r.Text,true));
    return Results.Accepted();
});
await app.RunAsync();
record Reply(string Phone,string Text);
record Envelope(string App,string Type,Incoming? Payload);
record Incoming(string Id,string Source,string Type,Body? Payload);
record Body(string Text);
