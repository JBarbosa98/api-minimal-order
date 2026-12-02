using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Domain.Shipping;

/// <summary>Shipping cost for one destination state, with an optional free-shipping threshold.</summary>
public sealed class ShippingRate
{
    private ShippingRate()
    {
    }

    public ShippingRate(string state, Money amount, Money? freeShippingThreshold)
    {
        State = BrazilianState.IsValid(state)
            ? BrazilianState.Normalize(state)
            : throw new ArgumentException($"UF inválida: '{state}'.", nameof(state));
        Amount = amount;
        FreeShippingThreshold = freeShippingThreshold;
    }

    public string State { get; private set; } = string.Empty;

    public Money Amount { get; private set; }

    public Money? FreeShippingThreshold { get; private set; }

    /// <summary>Shipping is free when the subtotal after discount reaches the threshold.</summary>
    public Money CalculateFor(Money subtotalAfterDiscount) =>
        FreeShippingThreshold is { } threshold && subtotalAfterDiscount >= threshold ? Money.Zero : Amount;
}
