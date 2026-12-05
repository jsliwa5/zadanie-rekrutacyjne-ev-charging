using EvCharging.Modules.Reservations.Exceptions;
using EvCharging.Modules.Reservations.Persistence;

namespace EvCharging.Modules.Reservations.Features.Chargers.GetChargerById;

public sealed class GetChargerByIdHandler(IChargerRepository repository)
{
    public async Task<ChargerResponse> HandleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var charger = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new ChargerNotFoundException(id);

        return ChargerResponse.FromEntity(charger);
    }
}

