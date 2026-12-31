using Sirius.Domain;

using Sirius.Application;
var flow=new Flow([new("Oi","Olá")]);
var decide=new DecideReply(new UnexpectedAssistant());
if(!flow.Valid() || await decide.Execute(flow," oi ",false)!="Olá" ||
    await decide.Execute(flow,"Oi",true)!=null ||
    new Flow([new("oi","a"),new(" OI ","b")]).Valid() ||
    new Flow([]).Valid()) throw new Exception("Falha nas regras");
Console.WriteLine("5 verificações passaram");

sealed class UnexpectedAssistant : IAssistant
{
    public Task<string?> Answer(string text) => throw new Exception("Unexpected AI call");
    public Task<Flow?> Draft(string purpose) => throw new Exception("Unexpected draft");
}
