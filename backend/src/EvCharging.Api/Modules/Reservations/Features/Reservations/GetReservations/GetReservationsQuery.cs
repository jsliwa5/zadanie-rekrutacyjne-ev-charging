using EvCharging.Modules.Reservations.Entities;

namespace EvCharging.Modules.Reservations.Features.Reservations.GetReservations;

public sealed record GetReservationsQuery(
    Guid? ChargerId,
    ReservationStatus? Status,
    DateTimeOffset? FromUtc,
    DateTimeOffset? ToUtc);

