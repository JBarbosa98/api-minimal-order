namespace OrderManagement.IntegrationTests.Infrastructure;

/// <summary>API backed by a temporary SQLite file (WAL mode), for concurrency and volume tests.</summary>
public sealed class FileDatabaseOrderApiFactory() : OrderApiFactory(NewDatabasePath())
{
    private static string NewDatabasePath() =>
        Path.Combine(Path.GetTempPath(), $"orders-test-{Guid.NewGuid():N}.db");

    public string DatabasePath => ConnectionString.Split(';')[0]["Data Source=".Length..];

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { string.Empty, "-wal", "-shm" })
        {
            try
            {
                File.Delete(DatabasePath + suffix);
            }
            catch (IOException)
            {
                // Best effort: the OS temp folder is cleaned eventually.
            }
        }
    }
}

/// <summary>API running with the Production environment, to check error bodies outside Development.</summary>
public sealed class ProductionOrderApiFactory() : OrderApiFactory(databaseFilePath: null, environment: "Production");
