using OrderManagement.Domain.Shipping;

namespace OrderManagement.Application.Abstractions;

public interface IShippingRateRepository
{
    Task<ShippingRate?> GetByStateAsync(string state, CancellationToken cancellationToken);
}
