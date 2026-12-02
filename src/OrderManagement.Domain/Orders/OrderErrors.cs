using OrderManagement.Domain.Common;

namespace OrderManagement.Domain.Orders;

public static class OrderErrors
{
    public static readonly Error CustomerIdRequired =
        Error.Validation("customerId", "O identificador do cliente é obrigatório.");

    public static readonly Error CustomerIdTooLong = Error.Validation(
        "customerId", $"O identificador do cliente deve ter no máximo {Order.MaxCustomerIdLength} caracteres.");

    public static readonly Error NoItems = Error.Validation("items", "O pedido precisa ter ao menos um item.");

    public static readonly Error TooManyItems =
        Error.Validation("items", $"O pedido pode ter no máximo {Order.MaxItems} itens.");

    public static Error DuplicateSku(string sku) =>
        Error.Validation("items", $"O SKU '{sku}' está repetido no pedido. Informe a quantidade total em um único item.");

    public static readonly Error UseCancellation = Error.BusinessRule(
        "order.use_cancellation", "Para cancelar o pedido, use a operação de cancelamento informando o motivo.");

    public static readonly Error NoteTooLong = Error.Validation(
        "note", $"A observação deve ter no máximo {OrderStatusHistoryEntry.NoteMaxLength} caracteres.");

    public static readonly Error ReasonRequired =
        Error.Validation("reason", "O motivo do cancelamento é obrigatório.");

    public static readonly Error ReasonTooLong = Error.Validation(
        "reason", $"O motivo do cancelamento deve ter no máximo {OrderStatusHistoryEntry.NoteMaxLength} caracteres.");

    public static Error NotCancellable(OrderStatus status) => Error.BusinessRule(
        "order.not_cancellable", $"O pedido está em '{status.ToDisplayName()}' e não pode mais ser cancelado.");

    public static Error InvalidTransition(OrderStatus from, OrderStatus to) => Error.BusinessRule(
        "order.invalid_transition",
        $"Não é permitido mudar o pedido de '{from.ToDisplayName()}' para '{to.ToDisplayName()}'.");

    public static Error FinalStatus(OrderStatus status) => Error.BusinessRule(
        "order.final_status",
        $"O pedido está em '{status.ToDisplayName()}', um estado final, e não pode ser alterado.");

    public static Error TotalMismatch(decimal expectedTotal, OrderPricing pricing) => Error.BusinessRule(
        "order.total_mismatch",
        $"O valor final informado ({ValueObjects.Money.From(expectedTotal).ToDisplay()}) " +
        $"difere do calculado ({pricing.Total.ToDisplay()}).",
        new Dictionary<string, object?>
        {
            ["pricing"] = new PricingBreakdown(
                pricing.Subtotal.Amount, pricing.Discount.Amount, pricing.ShippingCost.Amount, pricing.Total.Amount)
        });

    /// <summary>Calculated values returned to the client when the informed total does not match.</summary>
    public sealed record PricingBreakdown(decimal Subtotal, decimal Discount, decimal ShippingCost, decimal Total);
}
