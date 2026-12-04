using EvCharging.Modules.EnergyMix.Contracts;
using EvCharging.Modules.EnergyMix.Entities;

namespace EvCharging.Modules.EnergyMix.Features.GetOptimalWindow;

public static class SlidingWindowCalculator
{
    public const int MinDurationHours = 1;
    public const int MaxDurationHours = 6;

    private static readonly TimeSpan ExpectedSlotDuration = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Computes all continuous candidate windows of length <paramref name="durationHours"/> (N = H * 2 slots)
    /// in O(S) time, preserving chronological order without sorting and skipping windows with time gaps.
    /// </summary>
    public static IReadOnlyList<CandidateChargingWindow> CalculateCandidateWindows(
        IReadOnlyList<GenerationMixSlot> orderedSlots,
        int durationHours)
    {
        if (durationHours is < MinDurationHours or > MaxDurationHours)
        {
            throw new ArgumentOutOfRangeException(
                nameof(durationHours),
                durationHours,
                $"DurationHours must be between {MinDurationHours} and {MaxDurationHours}.");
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

            if (current.ToUtc - current.FromUtc != ExpectedSlotDuration)
            {
                contiguousCount = 0;
                runningCleanSum = 0m;
                continue;
            }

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
                var averageCleanPercent = Math.Round(
                    runningCleanSum / requiredSlots,
                    2,
                    MidpointRounding.AwayFromZero);

                candidates.Add(new CandidateChargingWindow(windowStart, current.ToUtc, averageCleanPercent));
            }
        }

        return candidates;
    }
}

