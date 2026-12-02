using OrderManagement.Application.Abstractions;
using OrderManagement.Application.Orders.List;
using OrderManagement.Domain.Orders;

namespace OrderManagement.UnitTests.Fakes;

public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly Dictionary<Guid, Order> _orders = [];

    public IReadOnlyCollection<Order> Orders => _orders.Values;

    public Task AddAsync(Order order, CancellationToken cancellationToken)
    {
        _orders[order.Id] = order;
        return Task.CompletedTask;
    }

    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_orders.GetValueOrDefault(id));

    public OrderSearchCriteria? LastCriteria { get; private set; }

    public Task<(IReadOnlyList<OrderSummary> Items, int TotalItems)> SearchAsync(
        OrderSearchCriteria criteria, int page, int pageSize, CancellationToken cancellationToken)
    {
        LastCriteria = criteria;
        var matches = _orders.Values
            .Where(o => criteria.CustomerId is null || o.CustomerId == criteria.CustomerId)
            .Where(o => criteria.Status is null || o.Status == criteria.Status)
            .Where(o => criteria.SalesChannel is null || o.SalesChannel == criteria.SalesChannel)
            .Where(o => criteria.CreatedFromUtc is null || o.CreatedAt >= criteria.CreatedFromUtc)
            .Where(o => criteria.CreatedBeforeUtc is null || o.CreatedAt < criteria.CreatedBeforeUtc)
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .ToList();
        IReadOnlyList<OrderSummary> items = matches
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrderSummary(o.Id, o.CustomerId, o.SalesChannel, o.Status, o.Total.Amount, o.Items.Count, o.CreatedAt))
            .ToList();
        return Task.FromResult((items, matches.Count));
    }

    /// <summary>Simulates another request having saved a different version of the order stored under <paramref name="id"/>.</summary>
    public void Replace(Guid id, Order order) => _orders[id] = order;
}
