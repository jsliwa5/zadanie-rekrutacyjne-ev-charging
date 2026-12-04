using EvCharging.Modules.EnergyMix.Persistence;
using EvCharging.Modules.EnergyMix.Sync;

namespace EvCharging.Modules.EnergyMix.Features.GetForecast;

public sealed class GetForecastHandler(
    IEnergyMixSyncService syncService,
    IEnergyMixRepository repository,
    TimeProvider timeProvider)
{
    public async Task<EnergyMixForecastResponse> HandleAsync(CancellationToken cancellationToken = default)
    {
        var syncResult = await syncService.EnsureFreshDataAsync(cancellationToken);

        var nowUtc = timeProvider.GetUtcNow().ToUniversalTime();
        var todayMidnightUtc = new DateTimeOffset(nowUtc.Year, nowUtc.Month, nowUtc.Day, 0, 0, 0, TimeSpan.Zero);
        var horizonEndUtc = todayMidnightUtc.AddDays(ForecastAggregator.ForecastDaysCount);

        var slots = await repository.GetSlotsAsync(todayMidnightUtc, horizonEndUtc, cancellationToken);
        var days = ForecastAggregator.BuildThreeDayForecast(slots, DateOnly.FromDateTime(todayMidnightUtc.UtcDateTime));

        return new EnergyMixForecastResponse(days, syncResult.IsStale, syncResult.LastSyncedAtUtc);
    }
}

