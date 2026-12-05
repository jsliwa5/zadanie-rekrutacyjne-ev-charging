namespace EvCharging.Shared.Exceptions;

public abstract class ConflictException(string message, string? errorCode = null)
    : AppException(message, StatusCodes.Status409Conflict, "Conflict", errorCode);

