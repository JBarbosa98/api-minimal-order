using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions;
using OrderManagement.Domain.Coupons;

namespace OrderManagement.Infrastructure.Persistence.Repositories;

internal sealed class CouponRepository(OrderDbContext context) : ICouponRepository
{
    public Task<Coupon?> GetByCodeAsync(string normalizedCode, CancellationToken cancellationToken) =>
        context.Coupons.AsNoTracking().FirstOrDefaultAsync(c => c.Code == normalizedCode, cancellationToken);
}
