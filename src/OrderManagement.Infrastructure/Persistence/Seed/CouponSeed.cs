using OrderManagement.Domain.Coupons;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Infrastructure.Persistence.Seed;

/// <summary>
/// Example coupons from data-model.md (R-16). Validity dates are whole days in Brasília time (UTC-3):
/// ValidFrom = 00:00:00.000 of the first day, ValidUntil = 23:59:59.999 of the last day, stored in UTC.
/// </summary>
internal static class CouponSeed
{
    private static readonly TimeSpan BrasiliaOffset = TimeSpan.FromHours(-3);

    public static IReadOnlyList<Coupon> All { get; } =
    [
        new("BEMVINDO10", CouponType.Percentage, 10m, isActive: true,
            StartOf(2026, 1, 1), EndOf(2099, 12, 31), minimumOrderValue: null),
        new("DESCONTO20", CouponType.FixedAmount, 20.00m, isActive: true,
            StartOf(2026, 1, 1), EndOf(2099, 12, 31), Money.From(100.00m)),
        new("EXPIRADO", CouponType.Percentage, 15m, isActive: true,
            StartOf(2025, 1, 1), EndOf(2025, 12, 31), minimumOrderValue: null),
        new("INATIVO", CouponType.FixedAmount, 10.00m, isActive: false,
            StartOf(2026, 1, 1), EndOf(2099, 12, 31), minimumOrderValue: null)
    ];

    private static DateTimeOffset StartOf(int year, int month, int day) =>
        new DateTimeOffset(year, month, day, 0, 0, 0, BrasiliaOffset).ToUniversalTime();

    private static DateTimeOffset EndOf(int year, int month, int day) =>
        new DateTimeOffset(year, month, day, 23, 59, 59, 999, BrasiliaOffset).ToUniversalTime();
}
