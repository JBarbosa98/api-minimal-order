using OrderManagement.Domain.Orders;

namespace OrderManagement.Api.Contracts;

/// <summary>Body of an order as defined in contracts/orders-api.md (OrderDetails).</summary>
public sealed record OrderDetailsResponse(
    Guid Id,
    string CustomerId,
    SalesChannel SalesChannel,
    PaymentMethod PaymentMethod,
    OrderStatus Status,
    IReadOnlyList<OrderItemResponse> Items,
    PricingResponse Pricing,
    AppliedCouponResponse? AppliedCoupon,
    ShippingAddressResponse ShippingAddress,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<StatusHistoryResponse> StatusHistory);

public sealed record OrderItemResponse(string Sku, int Quantity, decimal UnitPrice, decimal Subtotal);

public sealed record PricingResponse(decimal Subtotal, decimal Discount, decimal ShippingCost, decimal Total);

public sealed record AppliedCouponResponse(string Code, string Type, decimal Value);

public sealed record ShippingAddressResponse(
    string Street, string Number, string? Complement, string District, string City, string State, string ZipCode);

public sealed record StatusHistoryResponse(
    OrderStatus? PreviousStatus, OrderStatus NewStatus, DateTimeOffset OccurredAt, string Responsible, string? Note);
