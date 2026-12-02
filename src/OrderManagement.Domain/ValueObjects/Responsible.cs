using OrderManagement.Domain.Common;

namespace OrderManagement.Domain.ValueObjects;

/// <summary>
/// Who performed a status change: an operator, a system, the sales channel, or the customer's CPF.
/// Any value with exactly 11 digits (with or without CPF punctuation) is treated as a CPF.
/// </summary>
public sealed record Responsible
{
    public const int MaxLength = 100;
    private const string Field = "responsible";

    private Responsible(string value, bool isCpf)
    {
        Value = value;
        IsCpf = isCpf;
    }

    /// <summary>Stored value: trimmed text, or the 11 CPF digits.</summary>
    public string Value { get; }

    public bool IsCpf { get; }

    /// <summary>Value safe to show to API clients (CPF masked).</summary>
    public string DisplayValue => IsCpf ? Cpf.Create(Value).Value.Masked : Value;

    public static Result<Responsible> Create(string? input)
    {
        var trimmed = input?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            return Error.Validation(Field, "O responsável é obrigatório.");
        }

        if (trimmed.Length > MaxLength)
        {
            return Error.Validation(Field, $"O responsável deve ter no máximo {MaxLength} caracteres.");
        }

        if (!Cpf.LooksLikeCpf(trimmed))
        {
            return new Responsible(trimmed, isCpf: false);
        }

        var cpf = Cpf.Create(trimmed, Field);
        return cpf.IsSuccess
            ? new Responsible(cpf.Value.Digits, isCpf: true)
            : Error.Validation(Field, "O CPF informado como responsável é inválido.");
    }

    /// <summary>Rebuilds a value read from storage, which was validated when it was created.</summary>
    public static Responsible FromStored(string value) =>
        new(value, isCpf: value.Length == Cpf.Length && value.All(char.IsAsciiDigit));

    public override string ToString() => DisplayValue;
}
