using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions;
using OrderManagement.Domain.Shipping;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Infrastructure.Persistence.Repositories;

internal sealed class ShippingRateRepository(OrderDbContext context) : IShippingRateRepository
{
    public Task<ShippingRate?> GetByStateAsync(string state, CancellationToken cancellationToken)
    {
        var normalized = BrazilianState.Normalize(state);
        return context.ShippingRates.AsNoTracking().FirstOrDefaultAsync(r => r.State == normalized, cancellationToken);
    }
}
