using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders.List;

/// <param name="ItemCount">Number of distinct item lines (not the sum of units).</param>
public sealed record OrderSummary(
    Guid Id,
    string CustomerId,
    SalesChannel SalesChannel,
    OrderStatus Status,
    decimal Total,
    int ItemCount,
    DateTimeOffset CreatedAt);
