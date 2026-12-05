using EvCharging.Modules.Reservations.Persistence;

namespace EvCharging.Modules.Reservations.Features.Reservations.GetReservations;

public sealed class GetReservationsHandler(IReservationRepository repository)
{
    public async Task<IReadOnlyList<ReservationResponse>> HandleAsync(
        GetReservationsQuery query,
        CancellationToken cancellationToken = default)
    {
        var reservations = await repository.GetFilteredAsync(
            query.ChargerId,
            query.Status,
            query.FromUtc,
            query.ToUtc,
            cancellationToken);

        return reservations.Select(r => ReservationResponse.FromEntity(r)).ToList();
    }
}

