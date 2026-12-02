using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using OrderManagement.Domain.Coupons;
using OrderManagement.Domain.Orders;
using OrderManagement.Domain.Shipping;
using OrderManagement.Domain.ValueObjects;
using OrderManagement.Infrastructure.Persistence.Converters;

namespace OrderManagement.Infrastructure.Persistence;

public sealed class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    private const int EnumMaxLength = 20;

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<ShippingRate> ShippingRates => Set<ShippingRate>();

    public DbSet<Coupon> Coupons => Set<Coupon>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrderDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Money>().HaveConversion<MoneyToCentsConverter>();
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
        configurationBuilder.Properties<Responsible>()
            .HaveConversion<ResponsibleConverter>()
            .HaveMaxLength(Responsible.MaxLength);
        configurationBuilder.Properties<OrderStatus>().HaveConversion<string>().HaveMaxLength(EnumMaxLength);
        configurationBuilder.Properties<SalesChannel>().HaveConversion<string>().HaveMaxLength(EnumMaxLength);
        configurationBuilder.Properties<PaymentMethod>().HaveConversion<string>().HaveMaxLength(EnumMaxLength);
    }
}
