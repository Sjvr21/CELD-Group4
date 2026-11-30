using System.Net;
using System.Security.Cryptography;
using System.Net.Http.Json;
using Celd.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Npgsql;

namespace Celd.Api.Tests;

public sealed class TestApp : WebApplicationFactory<Program>
{
    public string TestPassword { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
    private readonly string dbPath=Path.Combine(Path.GetTempPath(),"celd-test-"+Guid.NewGuid().ToString("N")+".db");
    private readonly string? postgresAdmin = Environment.GetEnvironmentVariable("CELD_TEST_POSTGRES");
    private string? postgresConnection;
    private string? databaseName;
    public string Provider => postgresConnection is null ? "SQLite" : "PostgreSQL";

    private void PreparePostgres()
    {
        if (string.IsNullOrWhiteSpace(postgresAdmin)) return;
        var connection = new NpgsqlConnectionStringBuilder(postgresAdmin);
        // Never accept production URLs or non-local database servers in this destructive fixture.
        if (connection.Host is not ("localhost" or "127.0.0.1") || connection.Database != "postgres")
            throw new InvalidOperationException("CELD_TEST_POSTGRES must target localhost and the postgres maintenance database.");
        databaseName = "celd_test_" + Guid.NewGuid().ToString("N");
        using var admin = new NpgsqlConnection(postgresAdmin);
        admin.Open();
        using var create = new NpgsqlCommand($"CREATE DATABASE {databaseName}", admin);
        create.ExecuteNonQuery();
        connection.Database = databaseName;
        postgresConnection = connection.ConnectionString;
    }

    private bool disposed;
    protected override void Dispose(bool disposing)
    {
        if (disposed) return;
        disposed = true;
        base.Dispose(disposing);
        if (!disposing) return;
        if (databaseName is not null)
        {
            using var admin = new NpgsqlConnection(postgresAdmin);
            admin.Open();
            using var drop = new NpgsqlCommand($"DROP DATABASE {databaseName} WITH (FORCE)", admin);
            drop.ExecuteNonQuery();
        }
        else
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            foreach (var suffix in new[] { "", "-wal", "-shm" }) File.Delete(dbPath + suffix);
        }
    }

    public async Task FailHistoryWrites()
    {
        await using var db = Database();
        if (db.Database.IsNpgsql())
            await db.Database.ExecuteSqlRawAsync("""
                CREATE FUNCTION fail_history_write() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN RAISE EXCEPTION 'injected history write failure'; END; $$;
                CREATE TRIGGER fail_history BEFORE INSERT ON "HistoryEvents"
                FOR EACH ROW EXECUTE FUNCTION fail_history_write();
                """);
        else
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER fail_history BEFORE INSERT ON HistoryEvents
                BEGIN SELECT RAISE(ABORT, 'injected history write failure'); END;
                """);
    }

    private static string FindRoot()
    {
        var dir=new DirectoryInfo(AppContext.BaseDirectory);
        while(dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName,"server","Celd.Api","Celd.Api.csproj"))) return dir.FullName;
            dir=dir.Parent;
        }
        throw new InvalidOperationException("Could not find repository root for tests.");
    }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        PreparePostgres();
        builder.UseContentRoot(Path.Combine(FindRoot(),"server","Celd.Api"));
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_,configuration)=>
        {
            configuration.AddInMemoryCollection(new Dictionary<string,string?>
            {
                ["DATABASE_URL"]="",
                ["VERCEL"]="0",
                ["ConnectionStrings:Celd"]=$"Data Source={dbPath};Cache=Shared;Default Timeout=15",
                ["Seed:Student1Password"]=TestPassword,
                ["Seed:Student2Password"]=TestPassword,
                ["Seed:StaffPassword"]=TestPassword
            });
        });
        if (postgresConnection is not null)
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<CeldDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<CeldDbContext>>();
                services.AddDbContext<CeldDbContext>(o => o.UseNpgsql(postgresConnection));
            });
    }
    public HttpClient Client() => CreateClient(new WebApplicationFactoryClientOptions { HandleCookies=true });
    public CeldDbContext Database()
    {
        var opts=new DbContextOptionsBuilder<CeldDbContext>();
        if (postgresConnection is not null) opts.UseNpgsql(postgresConnection);
        else opts.UseSqlite($"Data Source={dbPath};Cache=Shared;Default Timeout=15");
        return new CeldDbContext(opts.Options);
    }
    public async Task<HttpClient> Login(string email)
    {
        var client=Client();
        using var response=await Post(client,"/api/auth/login",new { email, password=TestPassword });
        if(response.StatusCode!=HttpStatusCode.OK)
            throw new InvalidOperationException($"Test setup login failed: {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return client;
    }
    public Task<HttpClient> Student1()=>Login("student1@celd.local");
    public Task<HttpClient> Student2()=>Login("student2@celd.local");
    public Task<HttpClient> Staff()=>Login("staff@celd.local");

    public static async Task<HttpResponseMessage> Post(HttpClient c,string path,object? data=null)
    {
        var csrf=await c.GetFromJsonAsync<TokenResponse>("/api/auth/csrf");
        using var request=new HttpRequestMessage(HttpMethod.Post,path)
            {Content=JsonContent.Create(data??new { })};
        request.Headers.Add("X-CSRF-TOKEN",csrf!.RequestToken);
        return await c.SendAsync(request);
    }
    public sealed record TokenResponse(string RequestToken);
}
