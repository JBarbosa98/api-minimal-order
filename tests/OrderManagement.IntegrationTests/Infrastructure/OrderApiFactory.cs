using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace OrderManagement.IntegrationTests.Infrastructure;

/// <summary>
/// Hosts the real API in memory against an isolated SQLite database, with the real migrations and seed
/// applied on startup and a controllable clock.
/// </summary>
public class OrderApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection? _keepAlive;

    public OrderApiFactory() : this(databaseFilePath: null)
    {
    }

    /// <param name="databaseFilePath">Use a file database (needed for WAL/concurrency tests); null = in-memory.</param>
    protected OrderApiFactory(string? databaseFilePath, string environment = "Development")
    {
        Environment = environment;
        if (databaseFilePath is null)
        {
            ConnectionString = $"Data Source=file:orders-{Guid.NewGuid():N}?mode=memory&cache=shared";
            _keepAlive = new SqliteConnection(ConnectionString);
            _keepAlive.Open();
        }
        else
        {
            ConnectionString = $"Data Source={databaseFilePath};Default Timeout=30;Pooling=False";
        }
    }

    public string ConnectionString { get; }

    public string Environment { get; }

    public FakeTimeProvider Clock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environment);
        builder.UseSetting("ConnectionStrings:Orders", ConnectionString);
        builder.UseSetting("Database:Provider", "Sqlite");
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Clock));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _keepAlive?.Dispose();
        }
    }
}
