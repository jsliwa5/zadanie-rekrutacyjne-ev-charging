using EvCharging.Modules.EnergyMix.Contracts;
using EvCharging.Modules.EnergyMix.Entities;
using EvCharging.Modules.EnergyMix.Exceptions;

namespace EvCharging.Modules.EnergyMix;

public static class SlidingWindowCalculator
{
    public const int MinDurationHours = 1;
    public const int MaxDurationHours = 6;

    public static IReadOnlyList<CandidateChargingWindow> CalculateCandidateWindows(
        IReadOnlyList<GenerationMixSlot> orderedSlots,
        int durationHours)
    {
        if (durationHours is < MinDurationHours or > MaxDurationHours)
        {
            throw new InvalidChargingDurationException(durationHours);
        }

        var requiredSlots = durationHours * 2;
        if (orderedSlots.Count < requiredSlots)
        {
            return [];
        }

        var candidates = new List<CandidateChargingWindow>(orderedSlots.Count - requiredSlots + 1);
        var contiguousCount = 0;
        var runningCleanSum = 0m;

        for (var i = 0; i < orderedSlots.Count; i++)
        {
            var current = orderedSlots[i];

            // Gap in forecast data — restart the sliding window at the current slot.
            if (contiguousCount > 0 && current.FromUtc != orderedSlots[i - 1].ToUtc)
            {
                contiguousCount = 1;
                runningCleanSum = current.CleanEnergyPercent;
            }
            else
            {
                contiguousCount++;
                runningCleanSum += current.CleanEnergyPercent;

                if (contiguousCount > requiredSlots)
                {
                    runningCleanSum -= orderedSlots[i - requiredSlots].CleanEnergyPercent;
                    contiguousCount = requiredSlots;
                }
            }

            if (contiguousCount == requiredSlots)
            {
                var windowStart = orderedSlots[i - requiredSlots + 1].FromUtc;
                var averageCleanPercent = runningCleanSum / requiredSlots;

                candidates.Add(new CandidateChargingWindow(windowStart, current.ToUtc, averageCleanPercent));
            }
        }

        return candidates;
    }
}

