using OrderManagement.Domain.Common;

namespace OrderManagement.Domain.ValueObjects;

/// <summary>Brazilian individual taxpayer number, stored with digits only.</summary>
public sealed record Cpf
{
    public const int Length = 11;

    private Cpf(string digits) => Digits = digits;

    public string Digits { get; }

    /// <summary>Masked form that hides personal data: <c>***.456.789-**</c>.</summary>
    public string Masked => $"***.{Digits[3..6]}.{Digits[6..9]}-**";

    /// <summary>True when the text, ignoring dots, hyphens and surrounding spaces, has exactly 11 digits.</summary>
    public static bool LooksLikeCpf(string? input)
    {
        var stripped = Strip(input);
        return stripped.Length == Length && stripped.All(char.IsAsciiDigit);
    }

    public static Result<Cpf> Create(string? input, string field = "cpf")
    {
        if (!LooksLikeCpf(input))
        {
            return Error.Validation(field, "O CPF deve conter 11 dígitos.");
        }

        var digits = Strip(input);
        return HasValidCheckDigits(digits)
            ? new Cpf(digits)
            : Error.Validation(field, "O CPF informado é inválido.");
    }

    private static string Strip(string? input) =>
        (input ?? string.Empty).Trim().Replace(".", string.Empty).Replace("-", string.Empty);

    private static bool HasValidCheckDigits(string digits)
    {
        if (digits.Distinct().Count() == 1)
        {
            return false;
        }

        return CheckDigit(digits, 9) == digits[9] - '0'
            && CheckDigit(digits, 10) == digits[10] - '0';
    }

    private static int CheckDigit(string digits, int count)
    {
        var sum = 0;
        for (var i = 0; i < count; i++)
        {
            sum += (digits[i] - '0') * (count + 1 - i);
        }

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
