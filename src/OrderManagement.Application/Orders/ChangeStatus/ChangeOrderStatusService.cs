using OrderManagement.Application.Orders.Common;
using OrderManagement.Domain.Common;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Application.Orders.ChangeStatus;

/// <summary>Moves an order forward in its status flow, recording who did it (US4).</summary>
public sealed class ChangeOrderStatusService(OrderUpdateExecutor executor, TimeProvider timeProvider)
{
    public async Task<Result<OrderDetails>> ExecuteAsync(ChangeOrderStatusCommand command, CancellationToken cancellationToken)
    {
        var responsible = Responsible.Create(command.Responsible);
        if (responsible.IsFailure)
        {
            return Result.Failure<OrderDetails>(responsible.Errors);
        }

        var result = await executor.ExecuteAsync(
            command.OrderId,
            order => order.AdvanceTo(command.TargetStatus, responsible.Value, command.Note, timeProvider),
            cancellationToken);

        return result.IsSuccess ? OrderDetails.From(result.Value) : Result.Failure<OrderDetails>(result.Errors);
    }
}
