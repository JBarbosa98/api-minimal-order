using OrderManagement.Domain.Common;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Domain.Orders;

public sealed class OrderItem
{
    public const int SkuMaxLength = 50;

    private OrderItem()
    {
    }

    public int Id { get; private set; }

    public Guid OrderId { get; private set; }

    public string Sku { get; private set; } = string.Empty;

    public int Quantity { get; private set; }

    public Money UnitPrice { get; private set; }

    public Money Subtotal { get; private set; }

    /// <param name="field">Path used in error messages, e.g. <c>items[0]</c>.</param>
    public static Result<OrderItem> Create(string? sku, int quantity, decimal unitPrice, string field)
    {
        var errors = new List<Error>();
        var trimmedSku = sku?.Trim() ?? string.Empty;
        if (trimmedSku.Length == 0)
        {
            errors.Add(Error.Validation($"{field}.sku", "O SKU é obrigatório."));
        }
        else if (trimmedSku.Length > SkuMaxLength || !trimmedSku.All(IsSkuCharacter))
        {
            errors.Add(Error.Validation(
                $"{field}.sku", $"O SKU deve ter até {SkuMaxLength} caracteres, apenas letras, dígitos e hífen."));
        }

        if (quantity < 1)
        {
            errors.Add(Error.Validation($"{field}.quantity", "A quantidade deve ser maior que zero."));
        }

        if (unitPrice <= 0)
        {
            errors.Add(Error.Validation($"{field}.unitPrice", "O preço unitário deve ser maior que zero."));
        }
        else if (!Money.IsValidAmount(unitPrice))
        {
            errors.Add(Error.Validation($"{field}.unitPrice", "O preço unitário deve ter no máximo duas casas decimais."));
        }

        if (errors.Count > 0)
        {
            return Result.Failure<OrderItem>(errors);
        }

        var price = Money.From(unitPrice);
        return new OrderItem
        {
            Sku = trimmedSku,
            Quantity = quantity,
            UnitPrice = price,
            Subtotal = price * quantity
        };
    }

    internal void AttachTo(Guid orderId) => OrderId = orderId;

    private static bool IsSkuCharacter(char c) => char.IsAsciiLetterOrDigit(c) || c == '-';
}
