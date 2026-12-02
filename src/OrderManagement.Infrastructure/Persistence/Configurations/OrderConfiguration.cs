using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderManagement.Domain.Coupons;
using OrderManagement.Domain.Orders;
using OrderManagement.Domain.ValueObjects;
using OrderManagement.Infrastructure.Persistence.Converters;

namespace OrderManagement.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.CustomerId).HasMaxLength(Order.MaxCustomerIdLength).IsRequired();

        builder.OwnsOne(o => o.ShippingAddress, address =>
        {
            address.Property(a => a.Street).HasMaxLength(ShippingAddress.StreetMaxLength).IsRequired();
            address.Property(a => a.Number).HasMaxLength(ShippingAddress.NumberMaxLength).IsRequired();
            address.Property(a => a.Complement).HasMaxLength(ShippingAddress.ComplementMaxLength);
            address.Property(a => a.District).HasMaxLength(ShippingAddress.DistrictMaxLength).IsRequired();
            address.Property(a => a.City).HasMaxLength(ShippingAddress.CityMaxLength).IsRequired();
            address.Property(a => a.State).HasMaxLength(2).IsRequired();
            address.Property(a => a.ZipCode).HasMaxLength(ShippingAddress.ZipCodeLength).IsRequired();
        });
        builder.Navigation(o => o.ShippingAddress).IsRequired();

        builder.OwnsOne(o => o.AppliedCoupon, coupon =>
        {
            coupon.Property(c => c.Code).HasMaxLength(Coupon.CodeMaxLength).IsRequired();
            coupon.Property(c => c.Type).HasConversion<string>().HasMaxLength(20);
            coupon.Property(c => c.Value).HasConversion<HundredthsConverter>();
        });

        builder.Property(o => o.Version).IsConcurrencyToken();

        // Listing filters and ordering (FR-041, FR-042, SC-007).
        builder.HasIndex(o => o.CustomerId);
        builder.HasIndex(o => o.Status);
        builder.HasIndex(o => o.SalesChannel);
        builder.HasIndex(o => o.CreatedAt);

        builder.HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey(i => i.OrderId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(o => o.StatusHistory)
            .WithOne()
            .HasForeignKey(e => e.OrderId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
