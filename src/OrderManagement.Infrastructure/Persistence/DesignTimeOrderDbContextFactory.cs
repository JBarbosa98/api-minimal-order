using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OrderManagement.Infrastructure.Persistence;

/// <summary>
/// Used only by the dotnet-ef tool to create migrations, so the EF design package stays confined to this
/// project (constitution principle VI). The runtime configuration lives in <see cref="DependencyInjection"/>.
/// </summary>
internal sealed class DesignTimeOrderDbContextFactory : IDesignTimeDbContextFactory<OrderDbContext>
{
    public OrderDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<OrderDbContext>().UseSqlite("Data Source=orders.db").Options);
}
