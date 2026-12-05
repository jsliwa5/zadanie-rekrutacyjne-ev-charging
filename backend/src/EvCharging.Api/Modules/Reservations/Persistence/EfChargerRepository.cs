using EvCharging.Modules.Reservations.Entities;
using EvCharging.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EvCharging.Modules.Reservations.Persistence;

public sealed class EfChargerRepository(AppDbContext dbContext) : IChargerRepository
{
    public async Task<IReadOnlyList<Charger>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Chargers
            .AsNoTracking()
            .OrderBy(c => c.District)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

    public Task<Charger?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Chargers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
}
