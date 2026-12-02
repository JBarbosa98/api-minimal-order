using OrderManagement.Application.Abstractions;
using OrderManagement.Domain.Coupons;

namespace OrderManagement.UnitTests.Fakes;

public sealed class InMemoryCouponRepository : ICouponRepository
{
    private readonly Dictionary<string, Coupon> _coupons = new(StringComparer.Ordinal);

    public InMemoryCouponRepository Add(Coupon coupon)
    {
        _coupons[coupon.Code] = coupon;
        return this;
    }

    public void Remove(string code) => _coupons.Remove(code);

    public Task<Coupon?> GetByCodeAsync(string normalizedCode, CancellationToken cancellationToken) =>
        Task.FromResult(_coupons.GetValueOrDefault(normalizedCode));
}
