using OrderManagement.Application.Abstractions;
using OrderManagement.Domain.Common;

namespace OrderManagement.Application.Orders.List;

/// <summary>Lists orders with filters and pagination, newest first (US6).</summary>
public sealed class ListOrdersService(IOrderRepository orders, BusinessTimeZone timeZone)
{
    public async Task<Result<PagedResult<OrderSummary>>> ExecuteAsync(ListOrdersQuery query, CancellationToken cancellationToken)
    {
        var errors = Validate(query);
        if (errors.Count > 0)
        {
            return Result.Failure<PagedResult<OrderSummary>>(errors);
        }

        var criteria = new OrderSearchCriteria(
            string.IsNullOrWhiteSpace(query.CustomerId) ? null : query.CustomerId.Trim(),
            query.Status,
            query.SalesChannel,
            query.From is { } from ? timeZone.StartOfDayUtc(from) : null,
            query.To is { } to ? timeZone.EndOfDayExclusiveUtc(to) : null);

        var (items, totalItems) = await orders.SearchAsync(criteria, query.Page, query.PageSize, cancellationToken);
        return new PagedResult<OrderSummary>(items, query.Page, query.PageSize, totalItems);
    }

    private static List<Error> Validate(ListOrdersQuery query)
    {
        var errors = new List<Error>();
        if (query.Page < 1)
        {
            errors.Add(Error.Validation("page", "A página deve ser maior ou igual a 1."));
        }

        if (query.PageSize is < 1 or > ListOrdersQuery.MaxPageSize)
        {
            errors.Add(Error.Validation("pageSize", $"O tamanho da página deve estar entre 1 e {ListOrdersQuery.MaxPageSize}."));
        }

        if (query.From > query.To)
        {
            errors.Add(Error.Validation("from", "A data inicial deve ser anterior ou igual à data final."));
        }

        return errors;
    }
}
