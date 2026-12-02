namespace OrderManagement.IntegrationTests.Infrastructure;

// Client-side view of the contract in specs/001-order-management-api/contracts/orders-api.md.

public sealed record OrderDetailsDto(
    Guid Id,
    string CustomerId,
    string SalesChannel,
    string PaymentMethod,
    string Status,
    IReadOnlyList<OrderItemDto> Items,
    PricingDto Pricing,
    AppliedCouponDto? AppliedCoupon,
    AddressDto ShippingAddress,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<StatusHistoryDto> StatusHistory);

public sealed record OrderItemDto(string Sku, int Quantity, decimal UnitPrice, decimal Subtotal);

public sealed record PricingDto(decimal Subtotal, decimal Discount, decimal ShippingCost, decimal Total);

public sealed record AppliedCouponDto(string Code, string Type, decimal Value);

public sealed record AddressDto(
    string Street, string Number, string? Complement, string District, string City, string State, string ZipCode);

public sealed record StatusHistoryDto(
    string? PreviousStatus, string NewStatus, DateTimeOffset OccurredAt, string Responsible, string? Note);

public sealed record OrderSummaryDto(
    Guid Id, string CustomerId, string SalesChannel, string Status, decimal Total, int ItemCount, DateTimeOffset CreatedAt);

public sealed record PagedDto<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalItems, int TotalPages);
