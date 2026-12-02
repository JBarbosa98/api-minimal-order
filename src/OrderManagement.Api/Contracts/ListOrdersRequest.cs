using System.ComponentModel.DataAnnotations;
using System.Globalization;
using OrderManagement.Api.Validation;
using OrderManagement.Application.Orders.List;
using OrderManagement.Domain.Orders;

namespace OrderManagement.Api.Contracts;

/// <summary>
/// Query string of GET /api/orders. Enums and dates arrive as text and are validated here, so an invalid value
/// is reported on its own field instead of failing the whole binding. All rules live in <see cref="Validate"/>
/// so every invalid parameter is reported at once (FR-025): attribute errors would stop object-level checks.
/// </summary>
public sealed class ListOrdersRequest : IValidatableObject
{
    public const string DateFormat = "yyyy-MM-dd";

    public string? CustomerId { get; set; }

    public string? Status { get; set; }

    public string? SalesChannel { get; set; }

    public string? From { get; set; }

    public string? To { get; set; }

    public int? Page { get; set; }

    public int? PageSize { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CustomerId?.Length > Order.MaxCustomerIdLength)
        {
            yield return Invalid(nameof(CustomerId), "O identificador do cliente deve ter no máximo 64 caracteres.");
        }

        if (!string.IsNullOrWhiteSpace(Status) && !EnumValueAttribute.IsDefinedName(typeof(OrderStatus), Status))
        {
            yield return Invalid(nameof(Status), InvalidEnumMessage<OrderStatus>("status"));
        }

        if (!string.IsNullOrWhiteSpace(SalesChannel) && !EnumValueAttribute.IsDefinedName(typeof(SalesChannel), SalesChannel))
        {
            yield return Invalid(nameof(SalesChannel), InvalidEnumMessage<SalesChannel>("salesChannel"));
        }

        var fromValid = TryParseDate(From, out var from);
        var toValid = TryParseDate(To, out var to);
        if (!fromValid)
        {
            yield return Invalid(nameof(From), $"Data inválida. Use o formato {DateFormat}.");
        }

        if (!toValid)
        {
            yield return Invalid(nameof(To), $"Data inválida. Use o formato {DateFormat}.");
        }

        if (from is not null && to is not null && from > to)
        {
            yield return Invalid(nameof(From), "A data inicial deve ser anterior ou igual à data final.");
        }

        if (Page < 1)
        {
            yield return Invalid(nameof(Page), "A página deve ser maior ou igual a 1.");
        }

        if (PageSize is < 1 or > ListOrdersQuery.MaxPageSize)
        {
            yield return Invalid(nameof(PageSize), $"O tamanho da página deve estar entre 1 e {ListOrdersQuery.MaxPageSize}.");
        }
    }

    public static bool TryParseDate(string? text, out DateOnly? date)
    {
        date = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (!DateOnly.TryParseExact(text.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return false;
        }

        date = parsed;
        return true;
    }

    private static ValidationResult Invalid(string member, string message) => new(message, [member]);

    private static string InvalidEnumMessage<TEnum>(string field) where TEnum : struct, Enum =>
        $"Valor inválido para '{field}'. Valores aceitos: {string.Join(", ", Enum.GetNames<TEnum>())}.";
}
