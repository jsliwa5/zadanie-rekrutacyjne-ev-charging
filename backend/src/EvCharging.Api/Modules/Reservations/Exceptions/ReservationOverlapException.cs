using EvCharging.Shared.Exceptions;

namespace EvCharging.Modules.Reservations.Exceptions;

public sealed class ReservationOverlapException(Guid chargerId, DateTimeOffset startUtc, DateTimeOffset endUtc)
    : ConflictException(
        $"Charger '{chargerId}' is already reserved during an overlapping time slot ({startUtc:O} - {endUtc:O}).",
        "reservation_overlap");

