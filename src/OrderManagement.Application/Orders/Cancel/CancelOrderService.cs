using OrderManagement.Application.Orders.Common;
using OrderManagement.Domain.Common;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Application.Orders.Cancel;

/// <summary>Cancels an order that has not been shipped, requiring a reason (US5).</summary>
public sealed class CancelOrderService(OrderUpdateExecutor executor, TimeProvider timeProvider)
{
    public async Task<Result<OrderDetails>> ExecuteAsync(CancelOrderCommand command, CancellationToken cancellationToken)
    {
        var responsible = Responsible.Create(command.Responsible);
        if (responsible.IsFailure)
        {
            return Result.Failure<OrderDetails>(responsible.Errors);
        }

        var result = await executor.ExecuteAsync(
            command.OrderId,
            order => order.Cancel(command.Reason, responsible.Value, timeProvider),
            cancellationToken);

        return result.IsSuccess ? OrderDetails.From(result.Value) : Result.Failure<OrderDetails>(result.Errors);
    }
}
