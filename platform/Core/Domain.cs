namespace Sirius.Domain;

public record Rule(string Trigger, string Reply);
public record Flow(Rule[] Rules)
{
    public bool Valid() => Rules is { Length: >0 and <=30 } &&
        Rules.All(r => r?.Trigger is {Length: >0 and <=80} && r.Trigger.Trim().Length>0 &&
            r.Reply is {Length: >0 and <=1000} && r.Reply.Trim().Length>0) &&
        Rules.Select(r=>r.Trigger.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count()==Rules.Length;

    public string? Match(string text) => Rules.FirstOrDefault(r =>
        r.Trigger.Trim().Equals(text.Trim(), StringComparison.OrdinalIgnoreCase))?.Reply;
}
public record Job(string Tenant,string Id,string Phone,string Text,bool Outgoing=false);
public record Contact(int Id,string Tenant,string Name,string Phone);
