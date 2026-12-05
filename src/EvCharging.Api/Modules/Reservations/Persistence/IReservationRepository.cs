using EvCharging.Modules.Reservations.Entities;

namespace EvCharging.Modules.Reservations.Persistence;

public interface IReservationRepository
{
    Task<IReadOnlyList<Reservation>> GetFilteredAsync(
        Guid? chargerId,
        ReservationStatus? status,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        CancellationToken cancellationToken = default);

    Task<Reservation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Reservation?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> HasOverlappingActiveAsync(
        Guid chargerId,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reservation>> GetActiveInRangeAsync(
        IReadOnlyCollection<Guid> chargerIds,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default);

    Task AddAsync(Reservation reservation, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

