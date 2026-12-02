using OrderManagement.Application.Abstractions;
using OrderManagement.Domain.Common;
using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders.Common;

/// <summary>
/// Loads an order, applies a domain operation and saves it. When another request changed the order at the
/// same time, the order is loaded again and the operation is evaluated once more against the new state.
/// </summary>
public sealed class OrderUpdateExecutor(IOrderRepository orders, IUnitOfWork unitOfWork)
{
    private const int MaxAttempts = 2;

    public async Task<Result<Order>> ExecuteAsync(
        Guid orderId, Func<Order, Result> operation, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            var order = await orders.GetByIdAsync(orderId, cancellationToken);
            if (order is null)
            {
                return OrderApplicationErrors.NotFound;
            }

            var result = operation(order);
            if (result.IsFailure)
            {
                return Result.Failure<Order>(result.Errors);
            }

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return order;
            }
            catch (ConcurrencyConflictException) when (attempt < MaxAttempts)
            {
                unitOfWork.DiscardChanges();
            }
        }
    }
}
