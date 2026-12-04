using EvCharging.Modules.EnergyMix.Contracts;
using EvCharging.Modules.EnergyMix.Persistence;
using EvCharging.Modules.EnergyMix.Sync;

namespace EvCharging.Modules.EnergyMix.Features.GetOptimalWindow;

public sealed class EnergyMixQueryService(
    IEnergyMixSyncService syncService,
    IEnergyMixRepository repository,
    TimeProvider timeProvider) : IEnergyMixQueryService
{
    public async Task<CandidateWindowsResult> GetCandidateWindowsAsync(
        int durationHours,
        CancellationToken cancellationToken = default)
    {
        if (durationHours is < SlidingWindowCalculator.MinDurationHours or > SlidingWindowCalculator.MaxDurationHours)
        {
            throw new ArgumentOutOfRangeException(
                nameof(durationHours),
                durationHours,
                $"DurationHours must be between {SlidingWindowCalculator.MinDurationHours} and {SlidingWindowCalculator.MaxDurationHours}.");
        }

        var syncResult = await syncService.EnsureFreshDataAsync(cancellationToken);

        var nowUtc = timeProvider.GetUtcNow().ToUniversalTime();
        var todayMidnightUtc = new DateTimeOffset(nowUtc.Year, nowUtc.Month, nowUtc.Day, 0, 0, 0, TimeSpan.Zero);
        var horizonEndUtc = todayMidnightUtc.AddDays(3);

        var slots = await repository.GetSlotsAsync(nowUtc, horizonEndUtc, cancellationToken);
        var windows = SlidingWindowCalculator.CalculateCandidateWindows(slots, durationHours);

        return new CandidateWindowsResult(windows, syncResult.IsStale, syncResult.LastSyncedAtUtc);
    }
}

