namespace EvCharging.Modules.EnergyMix;

public static class UkCalendar
{
    public const int ForecastDaysCount = 3;

    private static readonly TimeZoneInfo UkTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");

    public static DateOnly GetUkDate(DateTimeOffset utcInstant)
    {
        var ukTime = TimeZoneInfo.ConvertTime(utcInstant, UkTimeZone);
        return DateOnly.FromDateTime(ukTime.Date);
    }

    public static DateTimeOffset GetStartOfUkDayUtc(DateOnly ukDate)
    {
        var localMidnight = ukDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var offset = UkTimeZone.GetUtcOffset(localMidnight);
        return new DateTimeOffset(localMidnight, offset).ToUniversalTime();
    }

    public static (DateOnly TodayUk, DateTimeOffset StartUtc, DateTimeOffset EndUtc) GetThreeDayWindowUtc(DateTimeOffset nowUtc)
    {
        var todayUk = GetUkDate(nowUtc);
        var startUtc = GetStartOfUkDayUtc(todayUk);
        var endUtc = GetStartOfUkDayUtc(todayUk.AddDays(ForecastDaysCount));
        return (todayUk, startUtc, endUtc);
    }

    /// <summary>
    /// Returns the expected number of 30-minute slots for a UK calendar day:
    /// 48 on standard days, 46 on spring-forward DST days, 50 on fall-back DST days.
    /// </summary>
    public static int GetExpectedSlotsForDay(DateOnly ukDate)
    {
        var dayStartUtc = GetStartOfUkDayUtc(ukDate);
        var nextDayStartUtc = GetStartOfUkDayUtc(ukDate.AddDays(1));
        return (int)((nextDayStartUtc - dayStartUtc).TotalMinutes / 30);
    }
}

