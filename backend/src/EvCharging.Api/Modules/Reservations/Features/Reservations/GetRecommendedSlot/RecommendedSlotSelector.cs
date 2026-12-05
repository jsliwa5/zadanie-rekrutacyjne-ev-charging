using EvCharging.Modules.EnergyMix.Contracts;
using EvCharging.Modules.Reservations.Entities;
using EvCharging.Modules.Reservations.Features.Chargers;

namespace EvCharging.Modules.Reservations.Features.Reservations.GetRecommendedSlot;

public sealed record ChargerWithDistance(Charger Charger, double? DistanceKm);

public static class RecommendedSlotSelector
{
    public static IReadOnlyList<ChargerWithDistance> OrderChargers(
        IReadOnlyList<Charger> chargers,
        double? userLat,
        double? userLng)
    {
        if (userLat.HasValue && userLng.HasValue)
        {
            return chargers
                .Select(c => new ChargerWithDistance(
                    c,
                    GeoDistance.CalculateHaversineKm(userLat.Value, userLng.Value, c.Latitude, c.Longitude)))
                .OrderBy(x => x.DistanceKm)
                .ThenBy(x => x.Charger.Name)
                .ToList();
        }

        return chargers
            .OrderBy(c => c.Name)
            .Select(c => new ChargerWithDistance(c, null))
            .ToList();
    }

    /// <summary>
    /// Selects the cleanest continuous candidate window that has at least one charger
    /// completely free across [StartUtc, EndUtc). Ties in clean energy percentage are broken
    /// by the shortest Haversine distance to a free charger (both within and across tied windows),
    /// then by earliest StartUtc, then deterministically by charger name.
    /// </summary>
    public static RecommendedWindowDto? SelectBestWindow(
        IReadOnlyList<CandidateChargingWindow> candidateWindows,
        IReadOnlyList<ChargerWithDistance> orderedChargers,
        IReadOnlyList<Reservation> activeReservations)
    {
        if (candidateWindows.Count == 0 || orderedChargers.Count == 0)
        {
            return null;
        }

        var reservationsByCharger = activeReservations
            .Where(r => r.Status == ReservationStatus.Active)
            .GroupBy(r => r.ChargerId)
            .ToDictionary(g => g.Key, g => g.ToList());

        CandidateChargingWindow? bestWindow = null;
        List<ChargerWithDistance>? bestAvailableChargers = null;

        foreach (var window in candidateWindows)
        {
            if (bestWindow is not null)
            {
                if (window.AverageCleanEnergyPercent < bestWindow.AverageCleanEnergyPercent)
                {
                    continue;
                }

                // If clean energy ties and no distance tie-breaker is active, the earlier window stays.
                if (window.AverageCleanEnergyPercent == bestWindow.AverageCleanEnergyPercent &&
                    !bestAvailableChargers![0].DistanceKm.HasValue)
                {
                    continue;
                }
            }

            List<ChargerWithDistance>? freeInWindow = null;

            foreach (var candidate in orderedChargers)
            {
                if (IsChargerFree(candidate.Charger.Id, window.StartUtc, window.EndUtc, reservationsByCharger))
                {
                    freeInWindow ??= [];
                    freeInWindow.Add(candidate);
                }
            }

            if (freeInWindow is not { Count: > 0 })
            {
                continue;
            }

            var isBetter = bestWindow is null
                || window.AverageCleanEnergyPercent > bestWindow.AverageCleanEnergyPercent
                || (window.AverageCleanEnergyPercent == bestWindow.AverageCleanEnergyPercent
                    && IsCloser(freeInWindow[0], bestAvailableChargers![0]));

            if (isBetter)
            {
                bestWindow = window;
                bestAvailableChargers = freeInWindow;
            }
        }

        if (bestWindow is null || bestAvailableChargers is null)
        {
            return null;
        }

        var suggested = ChargerResponse.FromEntity(bestAvailableChargers[0].Charger, bestAvailableChargers[0].DistanceKm);
        var others = bestAvailableChargers
            .Skip(1)
            .Select(x => ChargerResponse.FromEntity(x.Charger, x.DistanceKm))
            .ToList();

        return new RecommendedWindowDto(
            bestWindow.StartUtc,
            bestWindow.EndUtc,
            Math.Round(bestWindow.AverageCleanEnergyPercent, 2, MidpointRounding.AwayFromZero),
            suggested,
            others);
    }

    private static bool IsCloser(ChargerWithDistance candidate, ChargerWithDistance currentBest) =>
        candidate.DistanceKm.HasValue &&
        currentBest.DistanceKm.HasValue &&
        candidate.DistanceKm.Value < currentBest.DistanceKm.Value;

    private static bool IsChargerFree(
        Guid chargerId,
        DateTimeOffset windowStartUtc,
        DateTimeOffset windowEndUtc,
        Dictionary<Guid, List<Reservation>> reservationsByCharger)
    {
        if (!reservationsByCharger.TryGetValue(chargerId, out var chargerReservations))
        {
            return true;
        }

        foreach (var reservation in chargerReservations)
        {
            if (reservation.OverlapsWith(windowStartUtc, windowEndUtc))
            {
                return false;
            }
        }

        return true;
    }
}

