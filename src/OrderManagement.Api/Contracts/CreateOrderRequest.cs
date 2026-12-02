using System.ComponentModel.DataAnnotations;
using OrderManagement.Api.Validation;
using OrderManagement.Domain.Orders;

namespace OrderManagement.Api.Contracts;

public sealed class CreateOrderRequest : IValidatableObject
{
    [Required(ErrorMessage = "O identificador do cliente é obrigatório.")]
    [MaxLength(Order.MaxCustomerIdLength, ErrorMessage = "O identificador do cliente deve ter no máximo 64 caracteres.")]
    public string? CustomerId { get; init; }

    [Required(ErrorMessage = "O canal de venda é obrigatório.")]
    [EnumValue(typeof(SalesChannel))]
    public string? SalesChannel { get; init; }

    [Required(ErrorMessage = "O método de pagamento é obrigatório.")]
    [EnumValue(typeof(PaymentMethod))]
    public string? PaymentMethod { get; init; }

    [Required(ErrorMessage = "O pedido precisa ter ao menos um item.")]
    [MinLength(1, ErrorMessage = "O pedido precisa ter ao menos um item.")]
    [MaxLength(Order.MaxItems, ErrorMessage = "O pedido pode ter no máximo 100 itens.")]
    public List<CreateOrderItemRequest>? Items { get; init; }

    [Required(ErrorMessage = "O endereço de entrega é obrigatório.")]
    public ShippingAddressRequest? ShippingAddress { get; init; }

    [RegularExpression(@"^\s*[A-Za-z0-9-]{3,30}\s*$",
        ErrorMessage = "O código do cupom deve ter de 3 a 30 caracteres, apenas letras, dígitos e hífen.")]
    public string? CouponCode { get; init; }

    [Range(typeof(decimal), "0", "999999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "O valor final informado não pode ser negativo.")]
    [MaxDecimalPlaces(2, ErrorMessage = "O valor final informado deve ter no máximo duas casas decimais.")]
    public decimal? ExpectedTotal { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        (Items ?? [])
            .Where(item => !string.IsNullOrWhiteSpace(item.Sku))
            .GroupBy(item => item.Sku!.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => new ValidationResult(
                $"O SKU '{group.Key}' está repetido no pedido. Informe a quantidade total em um único item.",
                [nameof(Items)]));
}

public sealed class CreateOrderItemRequest
{
    [Required(ErrorMessage = "O SKU é obrigatório.")]
    [MaxLength(OrderItem.SkuMaxLength, ErrorMessage = "O SKU deve ter no máximo 50 caracteres.")]
    [RegularExpression("^[A-Za-z0-9-]+$", ErrorMessage = "O SKU deve conter apenas letras, dígitos e hífen.")]
    public string? Sku { get; init; }

    [Required(ErrorMessage = "A quantidade é obrigatória.")]
    [Range(1, int.MaxValue, ErrorMessage = "A quantidade deve ser maior que zero.")]
    public int? Quantity { get; init; }

    [Required(ErrorMessage = "O preço unitário é obrigatório.")]
    [Range(typeof(decimal), "0.01", "999999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "O preço unitário deve ser maior que zero.")]
    [MaxDecimalPlaces(2, ErrorMessage = "O preço unitário deve ter no máximo duas casas decimais.")]
    public decimal? UnitPrice { get; init; }
}

public sealed class ShippingAddressRequest
{
    [Required(ErrorMessage = "O logradouro é obrigatório.")]
    [MaxLength(200, ErrorMessage = "O logradouro deve ter no máximo 200 caracteres.")]
    public string? Street { get; init; }

    [Required(ErrorMessage = "O número é obrigatório.")]
    [MaxLength(20, ErrorMessage = "O número deve ter no máximo 20 caracteres.")]
    public string? Number { get; init; }

    [MaxLength(100, ErrorMessage = "O complemento deve ter no máximo 100 caracteres.")]
    public string? Complement { get; init; }

    [Required(ErrorMessage = "O bairro é obrigatório.")]
    [MaxLength(100, ErrorMessage = "O bairro deve ter no máximo 100 caracteres.")]
    public string? District { get; init; }

    [Required(ErrorMessage = "A cidade é obrigatória.")]
    [MaxLength(100, ErrorMessage = "A cidade deve ter no máximo 100 caracteres.")]
    public string? City { get; init; }

    [Required(ErrorMessage = "A UF é obrigatória.")]
    [BrazilianState]
    public string? State { get; init; }

    [Required(ErrorMessage = "O CEP é obrigatório.")]
    [RegularExpression(@"^\d{5}-?\d{3}$", ErrorMessage = "O CEP deve conter 8 dígitos.")]
    public string? ZipCode { get; init; }
}
