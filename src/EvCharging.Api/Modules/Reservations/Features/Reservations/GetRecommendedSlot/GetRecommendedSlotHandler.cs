using EvCharging.Modules.EnergyMix.Contracts;
using EvCharging.Modules.Reservations.Persistence;

namespace EvCharging.Modules.Reservations.Features.Reservations.GetRecommendedSlot;

public sealed class GetRecommendedSlotHandler(
    IChargerRepository chargerRepository,
    IReservationRepository reservationRepository,
    IEnergyMixQueryService energyMixQueryService)
{
    public async Task<RecommendedSlotResponse> HandleAsync(
        GetRecommendedSlotQuery query,
        CancellationToken cancellationToken = default)
    {
        var durationHours = query.DurationHours!.Value;

        var chargers = await chargerRepository.GetAllAsync(cancellationToken);
        var orderedChargers = RecommendedSlotSelector.OrderChargers(
            chargers,
            query.UserLat,
            query.UserLng);

        if (orderedChargers.Count == 0)
        {
            return new RecommendedSlotResponse(
                Status: RecommendedSlotStatus.NoAvailableSlots,
                DurationHours: durationHours,
                Recommendation: null,
                IsForecastStale: false,
                ForecastLastSyncedAtUtc: null);
        }

        var forecastResult = await energyMixQueryService.GetCandidateWindowsAsync(durationHours, cancellationToken);
        if (forecastResult.Windows.Count == 0)
        {
            return new RecommendedSlotResponse(
                Status: RecommendedSlotStatus.NoForecastWindows,
                DurationHours: durationHours,
                Recommendation: null,
                IsForecastStale: forecastResult.IsStale,
                ForecastLastSyncedAtUtc: forecastResult.LastSyncedAtUtc);
        }

        var minWindowStart = forecastResult.Windows[0].StartUtc;
        var maxWindowEnd = forecastResult.Windows[^1].EndUtc;
        var chargerIds = orderedChargers.Select(x => x.Charger.Id).ToArray();

        var activeReservations = await reservationRepository.GetActiveInRangeAsync(
            chargerIds,
            minWindowStart,
            maxWindowEnd,
            cancellationToken);

        var bestWindow = RecommendedSlotSelector.SelectBestWindow(
            forecastResult.Windows,
            orderedChargers,
            activeReservations);

        if (bestWindow is null)
        {
            return new RecommendedSlotResponse(
                Status: RecommendedSlotStatus.NoAvailableSlots,
                DurationHours: durationHours,
                Recommendation: null,
                IsForecastStale: forecastResult.IsStale,
                ForecastLastSyncedAtUtc: forecastResult.LastSyncedAtUtc);
        }

        return new RecommendedSlotResponse(
            Status: RecommendedSlotStatus.Available,
            DurationHours: durationHours,
            Recommendation: bestWindow,
            IsForecastStale: forecastResult.IsStale,
            ForecastLastSyncedAtUtc: forecastResult.LastSyncedAtUtc);
    }
}

