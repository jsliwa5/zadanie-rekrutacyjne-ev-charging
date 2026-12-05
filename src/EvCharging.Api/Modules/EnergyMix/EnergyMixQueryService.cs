using EvCharging.Modules.EnergyMix.Contracts;
using EvCharging.Modules.EnergyMix.Exceptions;
using EvCharging.Modules.EnergyMix.Persistence;
using EvCharging.Modules.EnergyMix.Sync;

namespace EvCharging.Modules.EnergyMix;

public sealed class EnergyMixQueryService(
    IEnergyMixSyncService syncService,
    IEnergyMixRepository repository,
    TimeProvider timeProvider) : IEnergyMixQueryService
{
    public const int CandidateHorizonHours = 48;

    public async Task<CandidateWindowsResult> GetCandidateWindowsAsync(
        int durationHours,
        CancellationToken cancellationToken = default)
    {
        if (durationHours is < SlidingWindowCalculator.MinDurationHours or > SlidingWindowCalculator.MaxDurationHours)
        {
            throw new InvalidChargingDurationException(durationHours);
        }

        var syncResult = await syncService.EnsureFreshDataAsync(cancellationToken);

        var nowUtc = timeProvider.GetUtcNow();
        var horizonEndUtc = nowUtc.AddHours(CandidateHorizonHours);

        var slots = await repository.GetSlotsAsync(nowUtc, horizonEndUtc, cancellationToken);
        var windows = SlidingWindowCalculator.CalculateCandidateWindows(slots, durationHours);

        return new CandidateWindowsResult(windows, syncResult.IsStale, syncResult.LastSyncedAtUtc);
    }
}

