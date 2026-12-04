namespace EvCharging.Shared.Exceptions;

public abstract class NotFoundException(string message, string? errorCode = null)
    : AppException(message, StatusCodes.Status404NotFound, "Not Found", errorCode);

