using System.Net.Http.Json;
using System.Text.Json;
using Sirius.Domain;
using Sirius.Application;
namespace Sirius.Infrastructure;

public sealed class Assistant(HttpClient http) : IAssistant
{
    async Task<string?> Generate(string instruction,string input)
    {
        if(Environment.GetEnvironmentVariable("AI_KEY") is not { Length: >0 } key) return null;
        using var request=new HttpRequestMessage(HttpMethod.Post,"https://api.openai.com/v1/chat/completions");
        request.Headers.Authorization=new("Bearer",key);
        request.Content=JsonContent.Create(new {model="gpt-4.1-mini", messages=new[]{
            new {role="system",content=instruction},new {role="user",content=input}}});
        try {
            using var response=await http.SendAsync(request);
            response.EnsureSuccessStatusCode();
            using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return json.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
        } catch(Exception e) when(e is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException){return null;}
    }
    public async Task<string?> Answer(string text)
    {
        if(Environment.GetEnvironmentVariable("AI_CHAT")!="true") return null;
        var reply=await Generate("Faça triagem em português. Não solicite dados sensíveis, não prometa ações, não invente preços ou políticas. Ofereça a opção atendente.",text);
        return reply is { Length: >0 and <=1000 } ? reply : null;
    }
    public async Task<Flow?> Draft(string purpose)
    {
        var raw=await Generate("Crie até 10 respostas curtas para WhatsApp em português. Retorne apenas JSON no formato {\"rules\":[{\"trigger\":\"oi\",\"reply\":\"Olá!\"}]}. Use gatilhos únicos.",purpose);
        try{
            var flow=JsonSerializer.Deserialize<Flow>(raw??"null",JsonSerializerOptions.Web);
            return flow?.Valid()==true ? flow : null;
        } catch(JsonException){return null;}
    }
}
