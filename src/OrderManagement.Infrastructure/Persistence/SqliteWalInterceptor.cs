using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace OrderManagement.Infrastructure.Persistence;

/// <summary>
/// Enables write-ahead logging on SQLite connections so reads do not block during writes (R-21).
/// This is the only provider-specific SQL in the solution and it stays in the infrastructure layer.
/// </summary>
internal sealed class SqliteWalInterceptor : DbConnectionInterceptor
{
    private const string EnableWal = "PRAGMA journal_mode=WAL;";

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var command = connection.CreateCommand();
        command.CommandText = EnableWal;
        command.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = EnableWal;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
