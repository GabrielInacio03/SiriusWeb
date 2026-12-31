using Sirius;
using Sirius.Domain;
using Sirius.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

var builder=WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<Registry>(o=>o.UseMySQL(Config.Get("SQL")));
var app=builder.Build();
using(var scope=app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<Registry>().Database.EnsureCreated();
var tenant=Config.Tenant;
var ai=new Assistant(new HttpClient{Timeout=TimeSpan.FromSeconds(10)});
app.Use(async(ctx,next)=>{
    if(!Config.Matches(ctx.Request.Headers["X-Service"],"SERVICE_KEY")){ctx.Response.StatusCode=401;return;}
    await next();
});
app.MapGet("/contacts",async(Registry db)=>await db.People.AsNoTracking().Where(x=>x.Tenant==tenant).OrderByDescending(x=>x.Id).Take(100).ToArrayAsync());
app.MapPost("/contacts",async(Person p, Registry db)=>{
    if(p.Name is not {Length:>0 and <=100} || p.Phone is null || !System.Text.RegularExpressions.Regex.IsMatch(p.Phone,@"^[0-9]{8,15}\z")) return Results.BadRequest();
    db.Add(new Contact(0,tenant,p.Name,p.Phone));
    await db.SaveChangesAsync();
    return Results.Ok();
});
app.MapGet("/flow",async(Registry db)=>{
    var current=await db.Flows.FindAsync(tenant);
    return current==null ? new Flow([new("oi","Olá! Como podemos ajudar?")]) : JsonSerializer.Deserialize<Flow>(current.Json);
});
app.MapPut("/flow",async(Flow flow,Registry db)=>{
    if(!flow.Valid()) return Results.BadRequest();
    var row=await db.Flows.FindAsync(tenant);
    if(row==null) db.Add(row=new Published{Id=tenant});
    row.Json=JsonSerializer.Serialize(flow);
    await db.SaveChangesAsync();
    return Results.Ok();
});
app.MapPost("/draft",async(Prompt p)=>p.Purpose is {Length:>0 and <=500} && await ai.Draft(p.Purpose) is {} f ? Results.Ok(f): Results.StatusCode(503));
app.MapAccess(tenant);
app.Run();
record Prompt(string Purpose);
record Person(string Name,string Phone);
class Published {public string Id{get;set;}="";public string Json{get;set;}="";}
class Registry(DbContextOptions<Registry> options):DbContext(options)
{
    public DbSet<Contact> People=>Set<Contact>();
    public DbSet<Published> Flows=>Set<Published>();
}
