using EvCharging.Modules.Reservations.Entities;
using EvCharging.Modules.Reservations.Exceptions;
using EvCharging.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EvCharging.Modules.Reservations.Persistence;

public sealed class EfReservationRepository(AppDbContext dbContext) : IReservationRepository
{
    public async Task<IReadOnlyList<Reservation>> GetFilteredAsync(
        Guid? chargerId,
        ReservationStatus? status,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Reservations
            .AsNoTracking()
            .Include(r => r.Charger)
            .AsQueryable();

        if (chargerId.HasValue)
        {
            query = query.Where(r => r.ChargerId == chargerId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        if (fromUtc.HasValue)
        {
            var from = fromUtc.Value.ToUniversalTime();
            query = query.Where(r => r.EndUtc > from);
        }

        if (toUtc.HasValue)
        {
            var to = toUtc.Value.ToUniversalTime();
            query = query.Where(r => r.StartUtc < to);
        }

        return await query
            .OrderBy(r => r.StartUtc)
            .ToListAsync(cancellationToken);
    }

    public Task<Reservation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Reservations
            .AsNoTracking()
            .Include(r => r.Charger)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<Reservation?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Reservations
            .Include(r => r.Charger)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Reservation>> GetActiveInRangeAsync(
        IReadOnlyCollection<Guid> chargerIds,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default)
    {
        if (chargerIds.Count == 0)
        {
            return [];
        }

        var from = fromUtc.ToUniversalTime();
        var to = toUtc.ToUniversalTime();

        return await dbContext.Reservations
            .AsNoTracking()
            .Where(r =>
                chargerIds.Contains(r.ChargerId) &&
                r.Status == ReservationStatus.Active &&
                r.StartUtc < to &&
                r.EndUtc > from)
            .ToListAsync(cancellationToken);
    }

    public async Task AddIfNoOverlapAsync(Reservation reservation, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Lock the target charger row for the duration of this transaction so concurrent
        // reservations on the same charger serialize cleanly without race conditions.
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM chargers WHERE id = {reservation.ChargerId} FOR UPDATE",
            cancellationToken);

        var hasOverlap = await dbContext.Reservations
            .AsNoTracking()
            .AnyAsync(r =>
                r.ChargerId == reservation.ChargerId &&
                r.Status == ReservationStatus.Active &&
                r.StartUtc < reservation.EndUtc &&
                r.EndUtc > reservation.StartUtc,
                cancellationToken);

        if (hasOverlap)
        {
            throw new ReservationOverlapException(reservation.ChargerId, reservation.StartUtc, reservation.EndUtc);
        }

        dbContext.Reservations.Add(reservation);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}

