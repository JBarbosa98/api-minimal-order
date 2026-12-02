using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders.ChangeStatus;

public sealed record ChangeOrderStatusCommand(Guid OrderId, OrderStatus TargetStatus, string? Responsible, string? Note);
