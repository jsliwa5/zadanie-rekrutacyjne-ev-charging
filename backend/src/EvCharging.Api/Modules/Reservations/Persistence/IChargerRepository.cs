using EvCharging.Modules.Reservations.Entities;

namespace EvCharging.Modules.Reservations.Persistence;

public interface IChargerRepository
{
    Task<IReadOnlyList<Charger>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Charger?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
