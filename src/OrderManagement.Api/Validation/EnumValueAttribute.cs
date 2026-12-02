using System.ComponentModel.DataAnnotations;

namespace OrderManagement.Api.Validation;

/// <summary>
/// Validates that a text is the name of a value of <see cref="EnumType"/> (case-insensitive). Enums are received
/// as text so an unknown value becomes a field error instead of breaking the whole request body.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class EnumValueAttribute(Type enumType) : ValidationAttribute
{
    public Type EnumType { get; } = enumType;

    public override bool IsValid(object? value) => value is null || IsDefinedName(EnumType, value as string);

    public override string FormatErrorMessage(string name) =>
        $"Valor inválido para '{ToCamelCase(name)}'. Valores aceitos: {string.Join(", ", Enum.GetNames(EnumType))}.";

    public static bool IsDefinedName(Type enumType, string? text) =>
        text is not null && Enum.GetNames(enumType).Any(n => string.Equals(n, text.Trim(), StringComparison.OrdinalIgnoreCase));

    private static string ToCamelCase(string name) =>
        name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name[1..];
}
