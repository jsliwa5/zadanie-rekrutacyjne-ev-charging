using EvCharging.Modules.EnergyMix;
using EvCharging.Modules.EnergyMix.Entities;
using EvCharging.Modules.EnergyMix.Exceptions;

namespace EvCharging.Tests.Unit.EnergyMix;

public sealed class SlidingWindowCalculatorTests
{
    private static readonly DateTimeOffset BaseTime = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CalculateCandidateWindows_ReturnsAllWindowsInChronologicalOrderWithAccurateAverages()
    {
        // 5 consecutive 30-min slots -> for 2h (4 slots) there should be 2 candidate windows
        var slots = CreateContiguousSlots(BaseTime, 40m, 60m, 80m, 100m, 20m);

        var windows = SlidingWindowCalculator.CalculateCandidateWindows(slots, durationHours: 2);

        Assert.Equal(2, windows.Count);

        // Window 1: [10:00, 12:00) -> avg(40, 60, 80, 100) = 70.00
        Assert.Equal(BaseTime, windows[0].StartUtc);
        Assert.Equal(BaseTime.AddHours(2), windows[0].EndUtc);
        Assert.Equal(70m, windows[0].AverageCleanEnergyPercent);

        // Window 2: [10:30, 12:30) -> avg(60, 80, 100, 20) = 65.00
        Assert.Equal(BaseTime.AddMinutes(30), windows[1].StartUtc);
        Assert.Equal(BaseTime.AddHours(2.5), windows[1].EndUtc);
        Assert.Equal(65m, windows[1].AverageCleanEnergyPercent);
    }

    [Fact]
    public void CalculateCandidateWindows_PreservesChronologicalOrder_EvenWhenLaterWindowIsCleaner()
    {
        var slots = CreateContiguousSlots(BaseTime, 10m, 20m, 90m, 95m);

        var windows = SlidingWindowCalculator.CalculateCandidateWindows(slots, durationHours: 1);

        Assert.Equal(3, windows.Count);
        Assert.True(windows[0].StartUtc < windows[1].StartUtc);
        Assert.True(windows[1].StartUtc < windows[2].StartUtc);
        Assert.Equal(15m, windows[0].AverageCleanEnergyPercent);
        Assert.Equal(55m, windows[1].AverageCleanEnergyPercent);
        Assert.Equal(92.5m, windows[2].AverageCleanEnergyPercent);
    }

    [Theory]
    [InlineData(1, 13, 12)]
    [InlineData(2, 13, 10)]
    [InlineData(3, 13, 8)]
    [InlineData(4, 13, 6)]
    [InlineData(5, 13, 4)]
    [InlineData(6, 13, 2)]
    public void CalculateCandidateWindows_SupportsFullAllowedDurationRange(
        int durationHours,
        int slotCount,
        int expectedWindowCount)
    {
        var values = Enumerable.Repeat(50m, slotCount).ToArray();
        var slots = CreateContiguousSlots(BaseTime, values);

        var windows = SlidingWindowCalculator.CalculateCandidateWindows(slots, durationHours);

        Assert.Equal(expectedWindowCount, windows.Count);
        Assert.All(windows, w =>
        {
            Assert.Equal(TimeSpan.FromHours(durationHours), w.EndUtc - w.StartUtc);
            Assert.Equal(50m, w.AverageCleanEnergyPercent);
        });
    }

    [Fact]
    public void CalculateCandidateWindows_SpansAcrossMidnight()
    {
        var lateEvening = new DateTimeOffset(2026, 12, 4, 22, 30, 0, TimeSpan.Zero);
        var slots = CreateContiguousSlots(lateEvening, 50m, 60m, 80m, 90m, 100m, 70m);

        var windows = SlidingWindowCalculator.CalculateCandidateWindows(slots, durationHours: 2);

        // [23:00, 01:00) spans midnight: avg(60, 80, 90, 100) = 82.50
        var midnightWindow = Assert.Single(windows, w =>
            w.StartUtc == new DateTimeOffset(2026, 12, 4, 23, 0, 0, TimeSpan.Zero) &&
            w.EndUtc == new DateTimeOffset(2026, 12, 5, 1, 0, 0, TimeSpan.Zero));

        Assert.Equal(82.5m, midnightWindow.AverageCleanEnergyPercent);
    }

    [Fact]
    public void CalculateCandidateWindows_WithTimeGap_SkipsWindowsCrossingGapAndResumesAfterGap()
    {
        var beforeGap = CreateContiguousSlots(BaseTime, 40m, 60m); // 10:00-11:00
        // Gap at 11:00-11:30
        var afterGap = CreateContiguousSlots(BaseTime.AddMinutes(90), 80m, 90m, 100m); // 11:30-13:00

        var slots = beforeGap.Concat(afterGap).ToList();

        var windows = SlidingWindowCalculator.CalculateCandidateWindows(slots, durationHours: 1);

        Assert.Equal(3, windows.Count);
        Assert.Equal(BaseTime, windows[0].StartUtc);
        Assert.Equal(BaseTime.AddHours(1), windows[0].EndUtc);
        Assert.Equal(50m, windows[0].AverageCleanEnergyPercent);

        Assert.Equal(BaseTime.AddMinutes(90), windows[1].StartUtc);
        Assert.Equal(BaseTime.AddMinutes(150), windows[1].EndUtc);
        Assert.Equal(85m, windows[1].AverageCleanEnergyPercent);

        Assert.Equal(BaseTime.AddMinutes(120), windows[2].StartUtc);
        Assert.Equal(BaseTime.AddMinutes(180), windows[2].EndUtc);
        Assert.Equal(95m, windows[2].AverageCleanEnergyPercent);
    }

    [Fact]
    public void CalculateCandidateWindows_WithNon30MinuteSlot_ResetsContiguity()
    {
        var slots = new List<GenerationMixSlot>
        {
            CreateSlot(BaseTime, BaseTime.AddMinutes(30), 60m),
            CreateSlot(BaseTime.AddMinutes(30), BaseTime.AddMinutes(45), 90m), // invalid 15-min slot
            CreateSlot(BaseTime.AddMinutes(45), BaseTime.AddMinutes(75), 80m),
            CreateSlot(BaseTime.AddMinutes(75), BaseTime.AddMinutes(105), 100m)
        };

        var windows = SlidingWindowCalculator.CalculateCandidateWindows(slots, durationHours: 1);

        var window = Assert.Single(windows);
        Assert.Equal(BaseTime.AddMinutes(45), window.StartUtc);
        Assert.Equal(BaseTime.AddMinutes(105), window.EndUtc);
        Assert.Equal(90m, window.AverageCleanEnergyPercent);
    }

    [Fact]
    public void CalculateCandidateWindows_WhenFewerSlotsThanRequired_ReturnsEmpty()
    {
        var slots = CreateContiguousSlots(BaseTime, 50m, 60m, 70m); // 3 slots, need 4 for 2h

        Assert.Empty(SlidingWindowCalculator.CalculateCandidateWindows([], durationHours: 1));
        Assert.Empty(SlidingWindowCalculator.CalculateCandidateWindows(slots, durationHours: 2));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(24)]
    public void CalculateCandidateWindows_WhenDurationOutOfRange_ThrowsInvalidChargingDurationException(int invalidHours)
    {
        var slots = CreateContiguousSlots(BaseTime, 50m, 50m);

        Assert.Throws<InvalidChargingDurationException>(
            () => SlidingWindowCalculator.CalculateCandidateWindows(slots, invalidHours));
    }

    private static List<GenerationMixSlot> CreateContiguousSlots(DateTimeOffset startUtc, params decimal[] cleanPercents) =>
        cleanPercents
            .Select((clean, idx) => CreateSlot(startUtc.AddMinutes(idx * 30), startUtc.AddMinutes((idx + 1) * 30), clean))
            .ToList();

    private static GenerationMixSlot CreateSlot(DateTimeOffset fromUtc, DateTimeOffset toUtc, decimal windCleanPercent) =>
        GenerationMixSlot.Create(
            fromUtc: fromUtc,
            toUtc: toUtc,
            biomass: 0m,
            coal: 0m,
            imports: 0m,
            gas: Math.Max(0m, 100m - windCleanPercent),
            nuclear: 0m,
            other: 0m,
            hydro: 0m,
            solar: 0m,
            wind: windCleanPercent);
}

