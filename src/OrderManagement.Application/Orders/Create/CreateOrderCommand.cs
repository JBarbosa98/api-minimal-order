using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders.Create;

public sealed record CreateOrderCommand(
    string? CustomerId,
    SalesChannel SalesChannel,
    PaymentMethod PaymentMethod,
    IReadOnlyList<CreateOrderItem> Items,
    CreateOrderAddress ShippingAddress,
    decimal? ExpectedTotal,
    string? CouponCode = null);

public sealed record CreateOrderItem(string? Sku, int Quantity, decimal UnitPrice);

public sealed record CreateOrderAddress(
    string? Street, string? Number, string? Complement, string? District, string? City, string? State, string? ZipCode);
