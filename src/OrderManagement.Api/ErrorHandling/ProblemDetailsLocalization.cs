namespace OrderManagement.Api.ErrorHandling;

/// <summary>Replaces the framework's default English titles so every error body is in Portuguese.</summary>
internal static class ProblemDetailsLocalization
{
    public static void Apply(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        if (problem is HttpValidationProblemDetails validation)
        {
            problem.Title = ErrorMessages.ValidationTitle;
            UseCamelCaseFieldNames(validation);
            return;
        }

        problem.Title = problem.Status switch
        {
            StatusCodes.Status400BadRequest when IsDefaultTitle(problem.Title) => ErrorMessages.InvalidParameters,
            StatusCodes.Status404NotFound when IsDefaultTitle(problem.Title) => ErrorMessages.NotFoundTitle,
            StatusCodes.Status405MethodNotAllowed => ErrorMessages.MethodNotAllowed,
            StatusCodes.Status415UnsupportedMediaType => ErrorMessages.UnsupportedMediaType,
            StatusCodes.Status500InternalServerError => ErrorMessages.Unexpected,
            _ => problem.Title
        };
    }

    /// <summary>
    /// Built-in validation reports C# property names ("Items[0].Quantity"); the contract uses the JSON names
    /// ("items[0].quantity"), the same as errors produced by the domain.
    /// </summary>
    private static void UseCamelCaseFieldNames(HttpValidationProblemDetails validation)
    {
        var errors = validation.Errors
            .GroupBy(e => ToCamelCasePath(e.Key))
            .ToDictionary(g => g.Key, g => g.SelectMany(e => e.Value).Distinct().ToArray());
        validation.Errors.Clear();
        foreach (var (field, messages) in errors)
        {
            validation.Errors[field] = messages;
        }
    }

    private static string ToCamelCasePath(string path) =>
        string.Join('.', path.Split('.').Select(segment =>
            segment.Length == 0 ? segment : char.ToLowerInvariant(segment[0]) + segment[1..]));

    private static bool IsDefaultTitle(string? title) =>
        title is null or "Bad Request" or "Not Found" or "One or more validation errors occurred.";
}
