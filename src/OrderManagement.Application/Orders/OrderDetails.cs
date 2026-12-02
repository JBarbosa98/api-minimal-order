using OrderManagement.Domain.Coupons;
using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders;

/// <summary>Read model with everything about one order. Responsible values are already masked for display.</summary>
public sealed record OrderDetails(
    Guid Id,
    string CustomerId,
    SalesChannel SalesChannel,
    PaymentMethod PaymentMethod,
    OrderStatus Status,
    IReadOnlyList<OrderItemDetails> Items,
    OrderPricingDetails Pricing,
    AppliedCouponDetails? AppliedCoupon,
    ShippingAddressDetails ShippingAddress,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<OrderStatusHistoryDetails> StatusHistory)
{
    public static OrderDetails From(Order order) => new(
        order.Id,
        order.CustomerId,
        order.SalesChannel,
        order.PaymentMethod,
        order.Status,
        order.Items.Select(i => new OrderItemDetails(i.Sku, i.Quantity, i.UnitPrice.Amount, i.Subtotal.Amount)).ToList(),
        new OrderPricingDetails(
            order.Subtotal.Amount, order.Discount.Amount, order.ShippingCost.Amount, order.Total.Amount),
        order.AppliedCoupon is { } coupon ? new AppliedCouponDetails(coupon.Code, coupon.Type, coupon.Value) : null,
        new ShippingAddressDetails(
            order.ShippingAddress.Street,
            order.ShippingAddress.Number,
            order.ShippingAddress.Complement,
            order.ShippingAddress.District,
            order.ShippingAddress.City,
            order.ShippingAddress.State,
            order.ShippingAddress.ZipCode),
        order.CreatedAt,
        order.UpdatedAt,
        order.StatusHistory
            .OrderBy(e => e.OccurredAt)
            .ThenBy(e => e.Id == 0 ? int.MaxValue : e.Id)
            .Select(e => new OrderStatusHistoryDetails(
                e.PreviousStatus, e.NewStatus, e.OccurredAt, e.Responsible.DisplayValue, e.Note))
            .ToList());
}

public sealed record OrderItemDetails(string Sku, int Quantity, decimal UnitPrice, decimal Subtotal);

public sealed record OrderPricingDetails(decimal Subtotal, decimal Discount, decimal ShippingCost, decimal Total);

public sealed record AppliedCouponDetails(string Code, CouponType Type, decimal Value);

public sealed record ShippingAddressDetails(
    string Street, string Number, string? Complement, string District, string City, string State, string ZipCode);

public sealed record OrderStatusHistoryDetails(
    OrderStatus? PreviousStatus, OrderStatus NewStatus, DateTimeOffset OccurredAt, string Responsible, string? Note);
