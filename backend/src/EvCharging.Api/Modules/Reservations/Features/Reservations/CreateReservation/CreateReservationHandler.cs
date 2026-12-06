using EvCharging.Modules.Reservations.Entities;
using EvCharging.Modules.Reservations.Exceptions;
using EvCharging.Modules.Reservations.Persistence;

namespace EvCharging.Modules.Reservations.Features.Reservations.CreateReservation;

public sealed class CreateReservationHandler(
    IChargerRepository chargerRepository,
    IReservationRepository reservationRepository,
    TimeProvider timeProvider)
{
    public async Task<ReservationResponse> HandleAsync(
        CreateReservationRequest request,
        CancellationToken cancellationToken = default)
    {
        var reservation = Reservation.Create(
            request.ChargerId,
            request.StartUtc,
            request.DurationHours,
            timeProvider.GetUtcNow());

        var charger = await chargerRepository.GetByIdAsync(request.ChargerId, cancellationToken)
            ?? throw new ChargerNotFoundException(request.ChargerId);

        await reservationRepository.AddIfNoOverlapAsync(reservation, cancellationToken);

        return ReservationResponse.FromEntity(reservation, charger);
    }
}

