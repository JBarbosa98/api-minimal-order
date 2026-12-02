using OrderManagement.Domain.Common;
using OrderManagement.Domain.Coupons;
using OrderManagement.Domain.Shipping;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Domain.Orders;

/// <summary>
/// Calculates order values in the order defined by data-model.md ("Cálculo de valores"):
/// item subtotals, order subtotal, discount, shipping and final total.
/// </summary>
public static class OrderPricingCalculator
{
    public static Result<OrderPricing> Calculate(IReadOnlyCollection<OrderItem> items, ShippingRate shippingRate) =>
        Calculate(items, shippingRate, coupon: null, now: default);

    /// <param name="coupon">Optional coupon; it must be valid at <paramref name="now"/>.</param>
    public static Result<OrderPricing> Calculate(
        IReadOnlyCollection<OrderItem> items, ShippingRate shippingRate, Coupon? coupon, DateTimeOffset now)
    {
        var subtotal = items.Aggregate(Money.Zero, (sum, item) => sum + item.Subtotal);

        var discount = Money.Zero;
        if (coupon is not null)
        {
            var couponValidation = coupon.Validate(subtotal, now);
            if (couponValidation.IsFailure)
            {
                return Result.Failure<OrderPricing>(couponValidation.Errors);
            }

            discount = coupon.CalculateDiscount(subtotal);
        }

        var subtotalAfterDiscount = subtotal - discount;
        var shippingCost = shippingRate.CalculateFor(subtotalAfterDiscount);

        return new OrderPricing(
            subtotal, discount, shippingCost, subtotalAfterDiscount + shippingCost, coupon?.ToApplied());
    }
}
