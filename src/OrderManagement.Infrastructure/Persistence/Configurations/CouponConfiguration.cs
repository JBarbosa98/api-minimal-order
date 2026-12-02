using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderManagement.Domain.Coupons;
using OrderManagement.Infrastructure.Persistence.Converters;
using OrderManagement.Infrastructure.Persistence.Seed;

namespace OrderManagement.Infrastructure.Persistence.Configurations;

internal sealed class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        builder.ToTable("Coupons");
        builder.HasKey(c => c.Code);
        builder.Property(c => c.Code).HasMaxLength(Coupon.CodeMaxLength);
        builder.Property(c => c.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.Value).HasConversion<HundredthsConverter>();
        builder.HasData(CouponSeed.All);
    }
}
