using System.ComponentModel.DataAnnotations;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Api.Validation;

/// <summary>Validates a "responsible" value with the domain rule (text up to 100 characters, or a valid CPF).</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class ResponsibleAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var result = Responsible.Create(value as string);
        return result.IsSuccess
            ? ValidationResult.Success
            : new ValidationResult(result.Error.Message, MemberNames(validationContext));
    }

    private static string[]? MemberNames(ValidationContext context) =>
        context.MemberName is null ? null : [context.MemberName];
}
