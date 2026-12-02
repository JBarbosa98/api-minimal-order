using OrderManagement.Domain.Common;

namespace OrderManagement.Application.Orders.Common;

public static class OrderApplicationErrors
{
    public static readonly Error NotFound = Error.NotFound("order.not_found", "Pedido não encontrado.");
}
