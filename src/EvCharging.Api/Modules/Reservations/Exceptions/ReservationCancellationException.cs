using EvCharging.Shared.Exceptions;

namespace EvCharging.Modules.Reservations.Exceptions;

public sealed class ReservationCancellationException(string message)
    : ConflictException(message, "reservation_cannot_be_cancelled");

