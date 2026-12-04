namespace EvCharging.Shared.Exceptions;

public abstract class ServiceUnavailableException(string message, string? errorCode = null)
    : AppException(message, StatusCodes.Status503ServiceUnavailable, "Service Unavailable", errorCode);

