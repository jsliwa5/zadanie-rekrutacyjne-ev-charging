using EvCharging.Shared.Exceptions;

namespace EvCharging.Modules.Reservations.Exceptions;

public sealed class ReservationNotFoundException(Guid reservationId)
    : NotFoundException($"Reservation '{reservationId}' was not found.", "reservation_not_found");

