using OrderManagement.Domain.Orders;

namespace OrderManagement.Api.Contracts;

public sealed record OrderSummaryResponse(
    Guid Id,
    string CustomerId,
    SalesChannel SalesChannel,
    OrderStatus Status,
    decimal Total,
    int ItemCount,
    DateTimeOffset CreatedAt);

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalItems, int TotalPages);
