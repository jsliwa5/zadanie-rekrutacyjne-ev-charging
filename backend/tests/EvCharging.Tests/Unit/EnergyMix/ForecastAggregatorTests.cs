using EvCharging.Modules.EnergyMix;
using EvCharging.Modules.EnergyMix.Entities;
using EvCharging.Modules.EnergyMix.Features.GetForecast;

namespace EvCharging.Tests.Unit.EnergyMix;

public sealed class ForecastAggregatorTests
{
    [Fact]
    public void BuildThreeDayForecast_FullPartialAndEmptyDays_ComputesExpectedMetadataAndAverages()
    {
        var startDate = new DateOnly(2026, 12, 4);
        var day1Start = UkCalendar.GetStartOfUkDayUtc(startDate);
        var day2Start = UkCalendar.GetStartOfUkDayUtc(startDate.AddDays(1));

        var slots = new List<GenerationMixSlot>();

        // Day 1: full 48 slots (alternating 20% and 40% wind -> avg 30% wind, 10% nuclear -> 40% clean)
        for (var i = 0; i < 48; i++)
        {
            var wind = i % 2 == 0 ? 20m : 40m;
            var gas = 100m - wind - 10m;
            slots.Add(GenerationMixSlot.Create(
                day1Start.AddMinutes(i * 30),
                day1Start.AddMinutes((i + 1) * 30),
                biomass: 0m, coal: 0m, imports: 0m, gas: gas, nuclear: 10m,
                other: 0m, hydro: 0m, solar: 0m, wind: wind));
        }

        // Day 2: partial 40 of 48 slots (55% clean)
        for (var i = 0; i < 40; i++)
        {
            slots.Add(GenerationMixSlot.Create(
                day2Start.AddMinutes(i * 30),
                day2Start.AddMinutes((i + 1) * 30),
                biomass: 5m, coal: 0m, imports: 5m, gas: 40m, nuclear: 15m,
                other: 0m, hydro: 5m, solar: 10m, wind: 20m));
        }

        // Day 3: no slots at all

        var result = ForecastAggregator.BuildThreeDayForecast(slots, startDate);

        Assert.Equal(3, result.Count);

        // Day 1
        Assert.Equal(startDate, result[0].Date);
        Assert.True(result[0].IsComplete);
        Assert.Equal(48, result[0].SlotsCount);
        Assert.Equal(48, result[0].ExpectedSlotsCount);
        Assert.Equal(40m, result[0].CleanEnergyPercent);
        Assert.NotNull(result[0].AverageMix);
        Assert.Equal(30m, result[0].AverageMix!.Wind);
        Assert.Equal(10m, result[0].AverageMix!.Nuclear);
        Assert.Equal(60m, result[0].AverageMix!.Gas);

        // Day 2
        Assert.Equal(startDate.AddDays(1), result[1].Date);
        Assert.False(result[1].IsComplete);
        Assert.Equal(40, result[1].SlotsCount);
        Assert.Equal(48, result[1].ExpectedSlotsCount);
        Assert.Equal(55m, result[1].CleanEnergyPercent);
        Assert.NotNull(result[1].AverageMix);
        Assert.Equal(5m, result[1].AverageMix!.Biomass);
        Assert.Equal(5m, result[1].AverageMix!.Hydro);
        Assert.Equal(10m, result[1].AverageMix!.Solar);

        // Day 3 (missing -> null instead of misleading zeros)
        Assert.Equal(startDate.AddDays(2), result[2].Date);
        Assert.False(result[2].IsComplete);
        Assert.Equal(0, result[2].SlotsCount);
        Assert.Equal(48, result[2].ExpectedSlotsCount);
        Assert.Null(result[2].AverageMix);
        Assert.Null(result[2].CleanEnergyPercent);
    }

    [Fact]
    public void BuildThreeDayForecast_DuringBst_Groups2330UtcSlotIntoNextUkDay()
    {
        var startDate = new DateOnly(2026, 7, 10);

        // 2026-07-10 23:30 UTC is 2026-07-11 00:30 BST in London -> belongs to Day 2 (2026-07-11)
        var bstMidnightSlot = GenerationMixSlot.Create(
            new DateTimeOffset(2026, 7, 10, 23, 30, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 11, 0, 0, 0, TimeSpan.Zero),
            0m, 0m, 0m, 20m, 0m, 0m, 0m, 0m, 80m);

        var result = ForecastAggregator.BuildThreeDayForecast([bstMidnightSlot], startDate);

        Assert.Equal(0, result[0].SlotsCount);
        Assert.Null(result[0].CleanEnergyPercent);

        Assert.Equal(new DateOnly(2026, 7, 11), result[1].Date);
        Assert.Equal(1, result[1].SlotsCount);
        Assert.Equal(80m, result[1].CleanEnergyPercent);
    }

    [Fact]
    public void BuildThreeDayForecast_OnSpringDstDay_MarksCompleteWith46Slots()
    {
        var dstDate = new DateOnly(2026, 3, 29);
        var dayStartUtc = UkCalendar.GetStartOfUkDayUtc(dstDate);

        var slots = Enumerable.Range(0, 46)
            .Select(i => GenerationMixSlot.Create(
                dayStartUtc.AddMinutes(i * 30),
                dayStartUtc.AddMinutes((i + 1) * 30),
                0m, 0m, 0m, 50m, 0m, 0m, 0m, 0m, 50m))
            .ToList();

        var result = ForecastAggregator.BuildThreeDayForecast(slots, dstDate);

        Assert.Equal(46, result[0].ExpectedSlotsCount);
        Assert.Equal(46, result[0].SlotsCount);
        Assert.True(result[0].IsComplete);
    }
}

