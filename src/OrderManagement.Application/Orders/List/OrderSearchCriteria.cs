using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders.List;

/// <summary>Filters already resolved to UTC instants: <c>CreatedFromUtc &lt;= CreatedAt &lt; CreatedBeforeUtc</c>.</summary>
public sealed record OrderSearchCriteria(
    string? CustomerId,
    OrderStatus? Status,
    SalesChannel? SalesChannel,
    DateTimeOffset? CreatedFromUtc,
    DateTimeOffset? CreatedBeforeUtc);
