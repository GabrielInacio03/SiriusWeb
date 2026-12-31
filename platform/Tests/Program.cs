using Sirius.Domain;
using Sirius.Infrastructure;
using Sirius.Application;
var flow=new Flow([new("Oi","Olá")]);
var decide=new DecideReply(new Assistant(new HttpClient()));
if(!flow.Valid() || await decide.Execute(flow," oi ",false)!="Olá" ||
    await decide.Execute(flow,"Oi",true)!=null ||
    new Flow([new("oi","a"),new(" OI ","b")]).Valid() ||
    new Flow([]).Valid()) throw new Exception("Falha nas regras");
Console.WriteLine("5 verificações passaram");
