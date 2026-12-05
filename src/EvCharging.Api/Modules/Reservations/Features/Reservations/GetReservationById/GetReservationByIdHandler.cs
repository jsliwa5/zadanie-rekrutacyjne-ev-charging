using EvCharging.Modules.Reservations.Exceptions;
using EvCharging.Modules.Reservations.Persistence;

namespace EvCharging.Modules.Reservations.Features.Reservations.GetReservationById;

public sealed class GetReservationByIdHandler(IReservationRepository repository)
{
    public async Task<ReservationResponse> HandleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var reservation = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new ReservationNotFoundException(id);

        return ReservationResponse.FromEntity(reservation);
    }
}

