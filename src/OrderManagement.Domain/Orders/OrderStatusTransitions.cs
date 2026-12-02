namespace OrderManagement.Domain.Orders;

/// <summary>The order state machine (data-model.md, "Máquina de estados").</summary>
public static class OrderStatusTransitions
{
    private static readonly IReadOnlyDictionary<OrderStatus, OrderStatus> NextStatus = new Dictionary<OrderStatus, OrderStatus>
    {
        [OrderStatus.Created] = OrderStatus.PaymentApproved,
        [OrderStatus.PaymentApproved] = OrderStatus.Picking,
        [OrderStatus.Picking] = OrderStatus.Shipped,
        [OrderStatus.Shipped] = OrderStatus.Delivered
    };

    private static readonly IReadOnlySet<OrderStatus> Cancellable =
        new HashSet<OrderStatus> { OrderStatus.Created, OrderStatus.PaymentApproved, OrderStatus.Picking };

    public static bool IsFinal(OrderStatus status) => status is OrderStatus.Delivered or OrderStatus.Cancelled;

    public static bool CanAdvance(OrderStatus from, OrderStatus to) =>
        NextStatus.TryGetValue(from, out var next) && next == to;

    public static bool CanCancel(OrderStatus from) => Cancellable.Contains(from);
}
