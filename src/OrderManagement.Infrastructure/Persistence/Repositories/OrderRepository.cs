using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.Orders.List;
using OrderManagement.Domain.Orders;

namespace OrderManagement.Infrastructure.Persistence.Repositories;

internal sealed class OrderRepository(OrderDbContext context) : IOrderRepository
{
    public async Task AddAsync(Order order, CancellationToken cancellationToken) =>
        await context.Orders.AddAsync(order, cancellationToken);

    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Orders
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<OrderSummary> Items, int TotalItems)> SearchAsync(
        OrderSearchCriteria criteria, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = context.Orders.AsNoTracking();
        if (criteria.CustomerId is not null)
        {
            query = query.Where(o => o.CustomerId == criteria.CustomerId);
        }

        if (criteria.Status is { } status)
        {
            query = query.Where(o => o.Status == status);
        }

        if (criteria.SalesChannel is { } channel)
        {
            query = query.Where(o => o.SalesChannel == channel);
        }

        if (criteria.CreatedFromUtc is { } from)
        {
            query = query.Where(o => o.CreatedAt >= from);
        }

        if (criteria.CreatedBeforeUtc is { } before)
        {
            query = query.Where(o => o.CreatedAt < before);
        }

        var totalItems = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new { o.Id, o.CustomerId, o.SalesChannel, o.Status, o.Total, ItemCount = o.Items.Count, o.CreatedAt })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => new OrderSummary(r.Id, r.CustomerId, r.SalesChannel, r.Status, r.Total.Amount, r.ItemCount, r.CreatedAt))
            .ToList();
        return (items, totalItems);
    }
}
