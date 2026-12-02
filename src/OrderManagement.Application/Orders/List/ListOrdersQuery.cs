using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders.List;

/// <param name="From">First day (inclusive) of creation, in Brasília time.</param>
/// <param name="To">Last day (inclusive) of creation, in Brasília time.</param>
public sealed record ListOrdersQuery(
    string? CustomerId = null,
    OrderStatus? Status = null,
    SalesChannel? SalesChannel = null,
    DateOnly? From = null,
    DateOnly? To = null,
    int Page = ListOrdersQuery.DefaultPage,
    int PageSize = ListOrdersQuery.DefaultPageSize)
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}
