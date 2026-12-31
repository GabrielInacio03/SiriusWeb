using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

static class Access
{
    static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public static void MapAccess(this WebApplication app, string tenant)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Registry>();
        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS SiriusAccounts (
                Id CHAR(32) PRIMARY KEY, Tenant VARCHAR(128) NOT NULL,
                DisplayName VARCHAR(100) NOT NULL, Profile VARCHAR(16) NOT NULL,
                TokenHash CHAR(64) NOT NULL UNIQUE, UNIQUE(Tenant,DisplayName))
            """);
        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS SiriusCompany (
                Tenant VARCHAR(128) PRIMARY KEY, Company VARCHAR(100) NOT NULL,
                Enterprise VARCHAR(15) NOT NULL)
            """);

        app.MapPost("/identify", async (Credential input, Registry store) => {
            if(input.Token is not {Length:64}) return Results.Unauthorized();
            var hash = Hash(input.Token);
            var account = await store.Database.SqlQuery<Account>(
                $"SELECT Id, DisplayName, Profile FROM SiriusAccounts WHERE Tenant={tenant} AND TokenHash={hash}"
            ).SingleOrDefaultAsync();
            return account is null ? Results.Unauthorized() : Results.Ok(account);
        });
        app.MapGet("/users", async (Registry store) => await store.Database.SqlQuery<Account>(
            $"SELECT Id, DisplayName, Profile FROM SiriusAccounts WHERE Tenant={tenant} ORDER BY DisplayName"
        ).ToArrayAsync());
        app.MapPost("/users", async (NewAccount input, Registry store) => {
            if(input.DisplayName?.Trim() is not {Length:>0 and <=100} name ||
               input.Profile is not ("ADM" or "Agente" or "Supervisor" or "Visitante"))
                return Results.BadRequest();
            var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
            var id = Guid.NewGuid().ToString("N");
            try {
                await store.Database.ExecuteSqlAsync(
                    $"INSERT INTO SiriusAccounts (Id,Tenant,DisplayName,Profile,TokenHash) VALUES ({id},{tenant},{name},{input.Profile},{Hash(token)})");
            } catch(MySql.Data.MySqlClient.MySqlException e) when(e.Number==1062) {
                return Results.Conflict();
            }
            return Results.Ok(new { token });
        });
        app.MapPost("/revoke", async (Revoke input, Registry store) =>
            await store.Database.ExecuteSqlAsync($"DELETE FROM SiriusAccounts WHERE Id={input.Id} AND Tenant={tenant}")==1
                ? Results.NoContent() : Results.NotFound());
        app.MapGet("/company", async (Registry store) => await store.Database.SqlQuery<CompanyInfo>(
            $"SELECT Company, Enterprise FROM SiriusCompany WHERE Tenant={tenant}"
        ).SingleOrDefaultAsync() ?? new CompanyInfo("",""));
        app.MapPut("/company", async (CompanyInfo input, Registry store) => {
            if(input.Company?.Trim() is not {Length:>0 and <=100} name || input.Enterprise is null ||
                !Regex.IsMatch(input.Enterprise,@"^(?:[0-9]{8,15})?\z")) return Results.BadRequest();
            await store.Database.ExecuteSqlAsync(
                $"INSERT INTO SiriusCompany (Tenant, Company, Enterprise) VALUES ({tenant},{name},{input.Enterprise}) ON DUPLICATE KEY UPDATE Company={name}, Enterprise={input.Enterprise}");
            return Results.NoContent();
        });
    }
}
record Account(string Id,string DisplayName,string Profile);
record Credential(string Token);
record NewAccount(string DisplayName,string Profile);
record Revoke(string Id);
record CompanyInfo(string Company,string Enterprise);
