using EvCharging.Modules.Reservations.Entities;

namespace EvCharging.Modules.Reservations.Features.Reservations;

public sealed record ReservationResponse(
    Guid Id,
    Guid ChargerId,
    string ChargerName,
    string ChargerDistrict,
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc,
    int DurationHours,
    ReservationStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CancelledAtUtc)
{
    public static ReservationResponse FromEntity(Reservation reservation, Charger? charger = null)
    {
        var resolvedCharger = charger ?? reservation.Charger;

        return new ReservationResponse(
            reservation.Id,
            reservation.ChargerId,
            resolvedCharger?.Name ?? string.Empty,
            resolvedCharger?.District ?? string.Empty,
            reservation.StartUtc,
            reservation.EndUtc,
            reservation.DurationHours,
            reservation.Status,
            reservation.CreatedAtUtc,
            reservation.CancelledAtUtc);
    }
}

