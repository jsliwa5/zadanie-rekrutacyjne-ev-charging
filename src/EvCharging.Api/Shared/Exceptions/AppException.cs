namespace EvCharging.Shared.Exceptions;

public abstract class AppException(
    string message,
    int statusCode,
    string title,
    string? errorCode = null) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Title { get; } = title;
    public string? ErrorCode { get; } = errorCode;
}

