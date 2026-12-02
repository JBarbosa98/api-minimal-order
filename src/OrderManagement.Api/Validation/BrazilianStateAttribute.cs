using System.ComponentModel.DataAnnotations;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Api.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class BrazilianStateAttribute : ValidationAttribute
{
    public BrazilianStateAttribute() => ErrorMessage = "A UF deve ser uma das 27 unidades federativas.";

    public override bool IsValid(object? value) => value is null || BrazilianState.IsValid(value as string);
}
