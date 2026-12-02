using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Application.Abstractions;
using OrderManagement.Infrastructure.Persistence;
using OrderManagement.Infrastructure.Persistence.Repositories;

namespace OrderManagement.Infrastructure;

public static class DependencyInjection
{
    public const string ProviderKey = "Database:Provider";
    public const string ConnectionStringName = "Orders";
    private const string SqliteProvider = "Sqlite";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<OrderDbContext>((serviceProvider, options) =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            ConfigureProvider(options, configuration);
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IShippingRateRepository, ShippingRateRepository>();
        services.AddScoped<ICouponRepository, CouponRepository>();
        return services;
    }

    /// <summary>Applies pending migrations, including reference data seeded by them.</summary>
    public static void MigrateDatabase(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<OrderDbContext>().Database.Migrate();
    }

    private static void ConfigureProvider(DbContextOptionsBuilder options, IConfiguration configuration)
    {
        var provider = configuration[ProviderKey] ?? SqliteProvider;
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"A connection string '{ConnectionStringName}' não está configurada.");

        switch (provider)
        {
            case SqliteProvider:
                options.UseSqlite(connectionString).AddInterceptors(new SqliteWalInterceptor());
                break;
            default:
                throw new NotSupportedException(
                    $"O provider de banco '{provider}' não é suportado. Valores aceitos: {SqliteProvider}.");
        }
    }
}
