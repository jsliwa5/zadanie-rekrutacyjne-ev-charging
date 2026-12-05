using EvCharging.Shared.Exceptions;

namespace EvCharging.Modules.Reservations.Exceptions;

public sealed class InvalidReservationException(string message)
    : BadRequestException(message, "invalid_reservation");

