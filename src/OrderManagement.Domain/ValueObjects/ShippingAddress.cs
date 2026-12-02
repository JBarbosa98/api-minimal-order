using OrderManagement.Domain.Common;

namespace OrderManagement.Domain.ValueObjects;

public sealed record ShippingAddress
{
    public const int StreetMaxLength = 200;
    public const int NumberMaxLength = 20;
    public const int ComplementMaxLength = 100;
    public const int DistrictMaxLength = 100;
    public const int CityMaxLength = 100;
    public const int ZipCodeLength = 8;

    private ShippingAddress()
    {
    }

    public string Street { get; private init; } = string.Empty;

    public string Number { get; private init; } = string.Empty;

    public string? Complement { get; private init; }

    public string District { get; private init; } = string.Empty;

    public string City { get; private init; } = string.Empty;

    public string State { get; private init; } = string.Empty;

    public string ZipCode { get; private init; } = string.Empty;

    public static Result<ShippingAddress> Create(
        string? street,
        string? number,
        string? complement,
        string? district,
        string? city,
        string? state,
        string? zipCode)
    {
        var errors = new List<Error>();

        RequireText(errors, "shippingAddress.street", "O logradouro", street, StreetMaxLength);
        RequireText(errors, "shippingAddress.number", "O número", number, NumberMaxLength);
        if (complement?.Trim().Length > ComplementMaxLength)
        {
            errors.Add(Error.Validation(
                "shippingAddress.complement", $"O complemento deve ter no máximo {ComplementMaxLength} caracteres."));
        }

        RequireText(errors, "shippingAddress.district", "O bairro", district, DistrictMaxLength);
        RequireText(errors, "shippingAddress.city", "A cidade", city, CityMaxLength, feminine: true);

        if (!BrazilianState.IsValid(state))
        {
            errors.Add(Error.Validation("shippingAddress.state", "A UF deve ser uma das 27 unidades federativas."));
        }

        var normalizedZipCode = NormalizeZipCode(zipCode);
        if (normalizedZipCode is null)
        {
            errors.Add(Error.Validation("shippingAddress.zipCode", "O CEP deve conter 8 dígitos."));
        }

        if (errors.Count > 0)
        {
            return Result.Failure<ShippingAddress>(errors);
        }

        return new ShippingAddress
        {
            Street = street!.Trim(),
            Number = number!.Trim(),
            Complement = string.IsNullOrWhiteSpace(complement) ? null : complement.Trim(),
            District = district!.Trim(),
            City = city!.Trim(),
            State = BrazilianState.Normalize(state),
            ZipCode = normalizedZipCode!
        };
    }

    /// <summary>Accepts <c>00000000</c> or <c>00000-000</c>; returns the 8 digits or null when invalid.</summary>
    public static string? NormalizeZipCode(string? zipCode)
    {
        var trimmed = zipCode?.Trim() ?? string.Empty;
        if (trimmed.Length == ZipCodeLength + 1 && trimmed[5] == '-')
        {
            trimmed = trimmed.Remove(5, 1);
        }

        return trimmed.Length == ZipCodeLength && trimmed.All(char.IsAsciiDigit) ? trimmed : null;
    }

    private static void RequireText(
        List<Error> errors, string field, string label, string? value, int maxLength, bool feminine = false)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            errors.Add(Error.Validation(field, $"{label} é {(feminine ? "obrigatória" : "obrigatório")}."));
        }
        else if (trimmed.Length > maxLength)
        {
            errors.Add(Error.Validation(field, $"{label} deve ter no máximo {maxLength} caracteres."));
        }
    }
}
