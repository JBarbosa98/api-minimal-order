using OrderManagement.Application.Abstractions;
using OrderManagement.Domain.Shipping;

namespace OrderManagement.UnitTests.Fakes;

public sealed class InMemoryShippingRateRepository : IShippingRateRepository
{
    private readonly Dictionary<string, ShippingRate> _rates = new(StringComparer.OrdinalIgnoreCase);

    public InMemoryShippingRateRepository Add(ShippingRate rate)
    {
        _rates[rate.State] = rate;
        return this;
    }

    public Task<ShippingRate?> GetByStateAsync(string state, CancellationToken cancellationToken) =>
        Task.FromResult(_rates.GetValueOrDefault(state));
}
