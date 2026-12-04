using EvCharging.Modules.EnergyMix.Entities;

namespace EvCharging.Modules.EnergyMix.Features.GetForecast;

public static class ForecastAggregator
{
    public static IReadOnlyList<DailyEnergyMixDto> BuildThreeDayForecast(
        IReadOnlyList<GenerationMixSlot> slots,
        DateOnly startDateUk)
    {
        var slotsByDate = slots
            .GroupBy(s => UkCalendar.GetUkDate(s.FromUtc))
            .ToDictionary(g => g.Key, g => g.ToList());

        var days = new List<DailyEnergyMixDto>(UkCalendar.ForecastDaysCount);

        for (var offset = 0; offset < UkCalendar.ForecastDaysCount; offset++)
        {
            var date = startDateUk.AddDays(offset);
            var expectedSlots = UkCalendar.GetExpectedSlotsForDay(date);

            if (!slotsByDate.TryGetValue(date, out var daySlots) || daySlots.Count == 0)
            {
                days.Add(new DailyEnergyMixDto(
                    Date: date,
                    AverageMix: null,
                    CleanEnergyPercent: null,
                    SlotsCount: 0,
                    ExpectedSlotsCount: expectedSlots,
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
                ExpectedSlotsCount: expectedSlots,
                IsComplete: daySlots.Count == expectedSlots));
        }

        return days;
    }

    private static decimal RoundAvg(List<GenerationMixSlot> slots, Func<GenerationMixSlot, decimal> selector) =>
        Math.Round(slots.Average(selector), 2, MidpointRounding.AwayFromZero);
}
