using OrderManagement.Application.Abstractions;
using OrderManagement.Application.Orders.Common;
using OrderManagement.Domain.Common;

namespace OrderManagement.Application.Orders.Get;

/// <summary>Returns the full details of one order (US2).</summary>
public sealed class GetOrderService(IOrderRepository orders)
{
    public async Task<Result<OrderDetails>> ExecuteAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken);
        return order is null ? OrderApplicationErrors.NotFound : OrderDetails.From(order);
    }
}
