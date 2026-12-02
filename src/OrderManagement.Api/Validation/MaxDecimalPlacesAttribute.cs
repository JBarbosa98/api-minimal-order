using System.ComponentModel.DataAnnotations;

namespace OrderManagement.Api.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class MaxDecimalPlacesAttribute(int decimalPlaces) : ValidationAttribute
{
    public int DecimalPlaces { get; } = decimalPlaces;

    public override bool IsValid(object? value) =>
        value is not decimal amount || decimal.Round(amount, DecimalPlaces) == amount;
}
