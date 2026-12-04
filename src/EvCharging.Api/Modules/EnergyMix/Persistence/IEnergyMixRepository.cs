using EvCharging.Modules.EnergyMix.Entities;

namespace EvCharging.Modules.EnergyMix.Persistence;

public interface IEnergyMixRepository
{
    Task<IReadOnlyList<GenerationMixSlot>> GetSlotsAsync(
        DateTimeOffset fromInclusiveUtc,
        DateTimeOffset toExclusiveUtc,
        CancellationToken cancellationToken = default);

    Task<EnergyMixSyncState?> GetSyncStateAsync(CancellationToken cancellationToken = default);

    Task<bool> HasSlotsInRangeAsync(
        DateTimeOffset fromInclusiveUtc,
        DateTimeOffset toExclusiveUtc,
        CancellationToken cancellationToken = default);

    Task UpsertSlotsAndCleanupAsync(
        IReadOnlyCollection<GenerationMixSlot> slots,
        DateTimeOffset cleanupBeforeUtc,
        DateTimeOffset syncedAtUtc,
        CancellationToken cancellationToken = default);

    Task RecordFailedSyncAttemptAsync(
        DateTimeOffset attemptAtUtc,
        string error,
        CancellationToken cancellationToken = default);
}
