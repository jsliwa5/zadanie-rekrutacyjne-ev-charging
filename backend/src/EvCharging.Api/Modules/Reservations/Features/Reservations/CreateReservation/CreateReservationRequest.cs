namespace EvCharging.Modules.Reservations.Features.Reservations.CreateReservation;

public sealed record CreateReservationRequest(
    Guid ChargerId,
    DateTimeOffset StartUtc,
    int DurationHours);

