using Sirius.Domain;
namespace Sirius.Application;

public interface IAssistant
{
    Task<string?> Answer(string text);
    Task<Flow?> Draft(string purpose);
}
public sealed class DecideReply(IAssistant ai)
{
    public async Task<string?> Execute(Flow? flow,string text,bool human)
    {
        if(human) return null;
        return flow?.Match(text) ?? await ai.Answer(text) ?? "Recebemos sua mensagem. Digite atendente para solicitar atendimento.";
    }
}
