using OrderManagement.Domain.Shipping;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Infrastructure.Persistence.Seed;

/// <summary>Example shipping table from data-model.md (R-16). Changes are made by a new migration.</summary>
internal static class ShippingRateSeed
{
    private static readonly Money FreeShippingThreshold = Money.From(300.00m);
    private static readonly Money SaoPaulo = Money.From(15.00m);
    private static readonly Money SouthAndSoutheast = Money.From(20.00m);
    private static readonly Money OtherStates = Money.From(30.00m);
    private static readonly string[] SouthAndSoutheastStates = ["RJ", "MG", "ES", "PR", "SC", "RS"];

    public static IReadOnlyList<ShippingRate> All { get; } = BrazilianState.All
        .Order(StringComparer.Ordinal)
        .Select(state => new ShippingRate(state, AmountFor(state), FreeShippingThreshold))
        .ToList();

    private static Money AmountFor(string state) => state switch
    {
        "SP" => SaoPaulo,
        _ when SouthAndSoutheastStates.Contains(state) => SouthAndSoutheast,
        _ => OtherStates
    };
}
