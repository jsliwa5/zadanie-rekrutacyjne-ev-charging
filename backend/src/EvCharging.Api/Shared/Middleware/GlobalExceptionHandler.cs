using EvCharging.Shared.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace EvCharging.Shared.Middleware;

public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private const string DefaultProblemType = "about:blank";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is AppException appException)
        {
            logger.LogWarning(appException, "Application exception: {Message}", appException.Message);

            return await WriteProblemAsync(
                httpContext,
                appException,
                appException.StatusCode,
                appException.Title,
                appException.Message,
                appException.ErrorCode);
        }

        if (exception is BadHttpRequestException badRequestException)
        {
            logger.LogWarning(badRequestException, "Bad HTTP request: {Message}", badRequestException.Message);

            var statusCode = badRequestException.StatusCode is >= 400 and < 500
                ? badRequestException.StatusCode
                : StatusCodes.Status400BadRequest;

            var title = ReasonPhrases.GetReasonPhrase(statusCode);
            if (string.IsNullOrEmpty(title))
            {
                title = "Bad Request";
            }

            var detail = statusCode switch
            {
                StatusCodes.Status415UnsupportedMediaType => "The request media type is not supported.",
                StatusCodes.Status413PayloadTooLarge => "The request payload is too large.",
                _ => "The request payload or query parameters are invalid."
            };

            return await WriteProblemAsync(
                httpContext,
                badRequestException,
                statusCode,
                title,
                detail,
                "invalid_request");
        }

        logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);

        return await WriteProblemAsync(
            httpContext,
            exception,
            StatusCodes.Status500InternalServerError,
            "Internal Server Error",
            "An unexpected error occurred on the server.",
            "internal_server_error");
    }

    private ValueTask<bool> WriteProblemAsync(
        HttpContext httpContext,
        Exception exception,
        int statusCode,
        string title,
        string detail,
        string? errorCode)
    {
        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Type = DefaultProblemType,
            Title = title,
            Detail = detail
        };

        if (errorCode is not null)
        {
            problemDetails.Extensions["errorCode"] = errorCode;
        }

        httpContext.Response.StatusCode = statusCode;

        return problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails
        });
    }
}
