using OrderManagement.Domain.Common;

namespace OrderManagement.Api.ErrorHandling;

/// <summary>Translates domain/application errors into HTTP responses. No business decision is made here.</summary>
internal static class ResultExtensions
{
    private const string GeneralField = "request";

    public static IResult ToProblem(this Result result, string? businessRuleTitle = null)
    {
        var error = result.Error;
        return error.Type switch
        {
            ErrorType.Validation => TypedResults.ValidationProblem(
                result.Errors
                    .Where(e => e.Type == ErrorType.Validation)
                    .GroupBy(e => e.Field ?? GeneralField)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray()),
                title: ErrorMessages.ValidationTitle),
            ErrorType.NotFound => TypedResults.Problem(
                title: ErrorMessages.NotFoundTitle,
                detail: error.Message,
                statusCode: StatusCodes.Status404NotFound,
                extensions: Extensions(error)),
            ErrorType.BusinessRule => TypedResults.Problem(
                title: businessRuleTitle ?? ErrorMessages.BusinessRuleTitle,
                detail: error.Message,
                statusCode: StatusCodes.Status422UnprocessableEntity,
                extensions: Extensions(error)),
            _ => throw new ArgumentOutOfRangeException(nameof(result), error.Type, null)
        };
    }

    private static Dictionary<string, object?> Extensions(Error error)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };
        foreach (var (key, value) in error.Details ?? new Dictionary<string, object?>())
        {
            extensions[key] = value;
        }

        return extensions;
    }
}
