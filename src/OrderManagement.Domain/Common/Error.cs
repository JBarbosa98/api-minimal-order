namespace OrderManagement.Domain.Common;

/// <summary>
/// Describes why an operation failed. <see cref="Message"/> is shown to API clients and is written in Portuguese.
/// </summary>
public sealed record Error(
    string Code,
    string Message,
    ErrorType Type,
    string? Field = null,
    IReadOnlyDictionary<string, object?>? Details = null)
{
    public static Error Validation(string field, string message) =>
        new("validation", message, ErrorType.Validation, field);

    public static Error NotFound(string code, string message) =>
        new(code, message, ErrorType.NotFound);

    public static Error BusinessRule(string code, string message, IReadOnlyDictionary<string, object?>? details = null) =>
        new(code, message, ErrorType.BusinessRule, Details: details);
}
