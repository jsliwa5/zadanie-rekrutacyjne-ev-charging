using EvCharging.Modules.Reservations.Exceptions;
using EvCharging.Modules.Reservations.Persistence;

namespace EvCharging.Modules.Reservations.Features.Reservations.CancelReservation;

public sealed class CancelReservationHandler(
    IReservationRepository reservationRepository,
    TimeProvider timeProvider)
{
    public async Task<ReservationResponse> HandleAsync(
        Guid reservationId,
        CancellationToken cancellationToken = default)
    {
        var reservation = await reservationRepository.GetTrackedByIdAsync(reservationId, cancellationToken)
            ?? throw new ReservationNotFoundException(reservationId);

        reservation.Cancel(timeProvider.GetUtcNow());
        await reservationRepository.SaveChangesAsync(cancellationToken);

        return ReservationResponse.FromEntity(reservation);
    }
}

