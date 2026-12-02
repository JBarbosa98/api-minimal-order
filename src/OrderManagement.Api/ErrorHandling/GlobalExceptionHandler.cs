using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace OrderManagement.Api.ErrorHandling;

/// <summary>
/// Turns malformed requests and unexpected failures into ProblemDetails in Portuguese,
/// without exposing exception text to clients (R-18).
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = Classify(httpContext, exception);
        if (status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Erro inesperado ao processar {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = status, Title = title }
        });
    }

    private static (int Status, string Title) Classify(HttpContext httpContext, Exception exception) =>
        exception switch
        {
            BadHttpRequestException { StatusCode: StatusCodes.Status415UnsupportedMediaType } =>
                (StatusCodes.Status415UnsupportedMediaType, ErrorMessages.UnsupportedMediaType),
            BadHttpRequestException { InnerException: JsonException } =>
                (StatusCodes.Status400BadRequest, ErrorMessages.MalformedBody),
            BadHttpRequestException when HasMissingBody(httpContext) =>
                (StatusCodes.Status400BadRequest, ErrorMessages.MalformedBody),
            BadHttpRequestException =>
                (StatusCodes.Status400BadRequest, ErrorMessages.InvalidParameters),
            _ => (StatusCodes.Status500InternalServerError, ErrorMessages.Unexpected)
        };

    private static bool HasMissingBody(HttpContext httpContext) =>
        HttpMethods.IsPost(httpContext.Request.Method) && httpContext.Request.ContentLength is null or 0;
}
