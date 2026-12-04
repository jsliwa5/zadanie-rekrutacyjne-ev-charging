namespace EvCharging.Modules.EnergyMix.Sync;

public sealed record EnergyMixSyncResult(bool IsStale, DateTimeOffset? LastSyncedAtUtc);

public interface IEnergyMixSyncService
{
    Task<EnergyMixSyncResult> EnsureFreshDataAsync(CancellationToken cancellationToken = default);
}

