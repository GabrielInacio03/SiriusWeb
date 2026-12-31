namespace Sirius;
public static class Config
{
    public static string Get(string key)=>Environment.GetEnvironmentVariable(key) is {Length:>0} value ? value : throw new InvalidOperationException(key);
    public static string Tenant=>Get("TENANT");
    public static bool Matches(string? supplied,string name)=>System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
        System.Text.Encoding.UTF8.GetBytes(supplied??""),System.Text.Encoding.UTF8.GetBytes(Get(name)));
}
