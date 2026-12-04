using EvCharging.Modules.EnergyMix.Entities;

namespace EvCharging.Modules.EnergyMix.Features.GetForecast;

public static class ForecastAggregator
{
    public const int ExpectedSlotsPerDay = 48;
    public const int ForecastDaysCount = 3;

    public static IReadOnlyList<DailyEnergyMixDto> BuildThreeDayForecast(
        IReadOnlyList<GenerationMixSlot> slots,
        DateOnly startDateUtc)
    {
        var slotsByDate = slots
            .GroupBy(s => DateOnly.FromDateTime(s.FromUtc.UtcDateTime))
            .ToDictionary(g => g.Key, g => g.ToList());

        var days = new List<DailyEnergyMixDto>(ForecastDaysCount);

        for (var offset = 0; offset < ForecastDaysCount; offset++)
        {
            var date = startDateUtc.AddDays(offset);
            if (!slotsByDate.TryGetValue(date, out var daySlots) || daySlots.Count == 0)
            {
                days.Add(new DailyEnergyMixDto(
                    Date: date,
                    AverageMix: new EnergyMixBreakdownDto(0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m),
                    CleanEnergyPercent: 0m,
                    SlotsCount: 0,
                    ExpectedSlotsCount: ExpectedSlotsPerDay,
                    IsComplete: false));
                continue;
            }

            var averageMix = new EnergyMixBreakdownDto(
                Biomass: RoundAvg(daySlots, s => s.Biomass),
                Coal: RoundAvg(daySlots, s => s.Coal),
                Imports: RoundAvg(daySlots, s => s.Imports),
                Gas: RoundAvg(daySlots, s => s.Gas),
                Nuclear: RoundAvg(daySlots, s => s.Nuclear),
                Other: RoundAvg(daySlots, s => s.Other),
                Hydro: RoundAvg(daySlots, s => s.Hydro),
                Solar: RoundAvg(daySlots, s => s.Solar),
                Wind: RoundAvg(daySlots, s => s.Wind));

            var cleanEnergyPercent = RoundAvg(daySlots, s => s.CleanEnergyPercent);

            days.Add(new DailyEnergyMixDto(
                Date: date,
                AverageMix: averageMix,
                CleanEnergyPercent: cleanEnergyPercent,
                SlotsCount: daySlots.Count,
                ExpectedSlotsCount: ExpectedSlotsPerDay,
                IsComplete: daySlots.Count == ExpectedSlotsPerDay));
        }

        return days;
    }

    private static decimal RoundAvg(List<GenerationMixSlot> slots, Func<GenerationMixSlot, decimal> selector) =>
        Math.Round(slots.Average(selector), 2, MidpointRounding.AwayFromZero);
}

