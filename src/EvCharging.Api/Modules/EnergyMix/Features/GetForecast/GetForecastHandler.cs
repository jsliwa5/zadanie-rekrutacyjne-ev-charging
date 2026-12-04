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

        var (todayUk, todayStartUtc, horizonEndUtc) = UkCalendar.GetThreeDayWindowUtc(timeProvider.GetUtcNow());

        var slots = await repository.GetSlotsAsync(todayStartUtc, horizonEndUtc, cancellationToken);
        var days = ForecastAggregator.BuildThreeDayForecast(slots, todayUk);

        return new EnergyMixForecastResponse(days, syncResult.IsStale, syncResult.LastSyncedAtUtc);
    }
}
