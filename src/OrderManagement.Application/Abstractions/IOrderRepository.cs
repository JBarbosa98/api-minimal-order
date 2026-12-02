using OrderManagement.Application.Orders.List;
using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Abstractions;

public interface IOrderRepository
{
    Task AddAsync(Order order, CancellationToken cancellationToken);

    /// <summary>Loads the order with items and history, tracked for changes.</summary>
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Returns one page of summaries matching all criteria, newest first, and the total number of matches.</summary>
    Task<(IReadOnlyList<OrderSummary> Items, int TotalItems)> SearchAsync(
        OrderSearchCriteria criteria, int page, int pageSize, CancellationToken cancellationToken);
}
