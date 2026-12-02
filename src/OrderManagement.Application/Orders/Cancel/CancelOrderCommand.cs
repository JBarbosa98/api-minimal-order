namespace OrderManagement.Application.Orders.Cancel;

public sealed record CancelOrderCommand(Guid OrderId, string? Reason, string? Responsible);
