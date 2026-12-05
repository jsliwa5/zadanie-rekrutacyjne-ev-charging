namespace EvCharging.Shared.Exceptions;

public abstract class BadRequestException(string message, string? errorCode = null)
    : AppException(message, StatusCodes.Status400BadRequest, "Bad Request", errorCode);

