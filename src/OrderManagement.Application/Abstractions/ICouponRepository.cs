using OrderManagement.Domain.Coupons;

namespace OrderManagement.Application.Abstractions;

public interface ICouponRepository
{
    /// <param name="normalizedCode">Code already normalized with <see cref="Coupon.NormalizeCode"/>.</param>
    Task<Coupon?> GetByCodeAsync(string normalizedCode, CancellationToken cancellationToken);
}
