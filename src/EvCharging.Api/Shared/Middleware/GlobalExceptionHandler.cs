using EvCharging.Shared.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EvCharging.Shared.Middleware;

public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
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
                appException.GetType().Name,
                appException.Title,
                appException.Message,
                appException.ErrorCode);
        }

        if (exception is BadHttpRequestException badRequestException)
        {
            logger.LogWarning(badRequestException, "Bad HTTP request: {Message}", badRequestException.Message);

            return await WriteProblemAsync(
                httpContext,
                badRequestException,
                StatusCodes.Status400BadRequest,
                "BadHttpRequest",
                "Bad Request",
                badRequestException.Message,
                "invalid_request");
        }

        logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);

        return await WriteProblemAsync(
            httpContext,
            exception,
            StatusCodes.Status500InternalServerError,
            "InternalServerError",
            "Internal Server Error",
            "An unexpected error occurred on the server.",
            null);
    }

    private ValueTask<bool> WriteProblemAsync(
        HttpContext httpContext,
        Exception exception,
        int statusCode,
        string type,
        string title,
        string detail,
        string? errorCode)
    {
        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Type = type,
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
