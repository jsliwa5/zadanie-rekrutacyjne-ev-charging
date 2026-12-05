using EvCharging.Modules.EnergyMix;

namespace EvCharging.Tests.Unit.EnergyMix;

public sealed class UkCalendarTests
{
    [Fact]
    public void GetExpectedSlotsForDay_Returns48_OnStandardDay()
    {
        Assert.Equal(48, UkCalendar.GetExpectedSlotsForDay(new DateOnly(2026, 12, 4)));
        Assert.Equal(48, UkCalendar.GetExpectedSlotsForDay(new DateOnly(2026, 7, 10)));
    }

    [Fact]
    public void GetExpectedSlotsForDay_Returns46_OnSpringForwardDstDay()
    {
        // Last Sunday of March 2026: UK clocks jump 01:00 -> 02:00 (23h day = 46 half-hour slots)
        Assert.Equal(46, UkCalendar.GetExpectedSlotsForDay(new DateOnly(2026, 3, 29)));
    }

    [Fact]
    public void GetExpectedSlotsForDay_Returns50_OnFallBackDstDay()
    {
        // Last Sunday of October 2026: UK clocks repeat 01:00 -> 02:00 (25h day = 50 half-hour slots)
        Assert.Equal(50, UkCalendar.GetExpectedSlotsForDay(new DateOnly(2026, 10, 25)));
    }

    [Fact]
    public void GetUkDate_ConvertsUtcTimestampToNextDay_DuringBst()
    {
        var utcInstant = new DateTimeOffset(2026, 7, 10, 23, 30, 0, TimeSpan.Zero);

        var ukDate = UkCalendar.GetUkDate(utcInstant);

        Assert.Equal(new DateOnly(2026, 7, 11), ukDate);
    }

    [Fact]
    public void GetStartOfUkDayUtc_ReturnsPreviousDay23Utc_DuringBst()
    {
        var startUtc = UkCalendar.GetStartOfUkDayUtc(new DateOnly(2026, 7, 11));

        Assert.Equal(new DateTimeOffset(2026, 7, 10, 23, 0, 0, TimeSpan.Zero), startUtc);
        Assert.Equal(TimeSpan.Zero, startUtc.Offset);
    }

    [Fact]
    public void GetThreeDayWindowUtc_ReturnsExactUkDayBounds_InWinterAndSummer()
    {
        var winterNow = new DateTimeOffset(2026, 12, 4, 15, 0, 0, TimeSpan.Zero);
        var (winterDate, winterStart, winterEnd) = UkCalendar.GetThreeDayWindowUtc(winterNow);

        Assert.Equal(new DateOnly(2026, 12, 4), winterDate);
        Assert.Equal(new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero), winterStart);
        Assert.Equal(new DateTimeOffset(2026, 12, 7, 0, 0, 0, TimeSpan.Zero), winterEnd);

        var summerNow = new DateTimeOffset(2026, 7, 10, 23, 30, 0, TimeSpan.Zero);
        var (summerDate, summerStart, summerEnd) = UkCalendar.GetThreeDayWindowUtc(summerNow);

        Assert.Equal(new DateOnly(2026, 7, 11), summerDate);
        Assert.Equal(new DateTimeOffset(2026, 7, 10, 23, 0, 0, TimeSpan.Zero), summerStart);
        Assert.Equal(new DateTimeOffset(2026, 7, 13, 23, 0, 0, TimeSpan.Zero), summerEnd);
    }
}

