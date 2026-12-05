using EvCharging.Modules.Reservations.Entities;
using EvCharging.Modules.Reservations.Exceptions;

namespace EvCharging.Tests.Unit.Reservations;

public sealed class ReservationTests
{
    private static readonly Guid ChargerId = Guid.Parse("20000000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithValidFutureHalfHourSlot_CreatesActiveReservationNormalizedToUtc()
    {
        var startWithOffset = new DateTimeOffset(2026, 12, 5, 13, 30, 0, TimeSpan.FromHours(1));

        var reservation = Reservation.Create(ChargerId, startWithOffset, durationHours: 3, NowUtc);

        Assert.NotEqual(Guid.Empty, reservation.Id);
        Assert.Equal(ChargerId, reservation.ChargerId);
        Assert.Equal(new DateTimeOffset(2026, 12, 5, 12, 30, 0, TimeSpan.Zero), reservation.StartUtc);
        Assert.Equal(new DateTimeOffset(2026, 12, 5, 15, 30, 0, TimeSpan.Zero), reservation.EndUtc);
        Assert.Equal(TimeSpan.Zero, reservation.StartUtc.Offset);
        Assert.Equal(3, reservation.DurationHours);
        Assert.Equal(ReservationStatus.Active, reservation.Status);
        Assert.Null(reservation.CancelledAtUtc);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(12)]
    public void Create_WithDurationOutsideAllowedRange_ThrowsInvalidReservationException(int invalidDuration)
    {
        var futureStart = NowUtc.AddHours(2);

        Assert.Throws<InvalidReservationException>(
            () => Reservation.Create(ChargerId, futureStart, invalidDuration, NowUtc));
    }

    [Theory]
    [InlineData(12, 7, 0, 0)]
    [InlineData(12, 15, 0, 0)]
    [InlineData(12, 30, 1, 0)]
    [InlineData(12, 0, 0, 1)]
    public void Create_WithUnalignedStartTime_ThrowsInvalidReservationException(
        int hour,
        int minute,
        int second,
        int millisecond)
    {
        var unalignedStart = new DateTimeOffset(2026, 12, 5, hour, minute, second, millisecond, TimeSpan.Zero);

        Assert.Throws<InvalidReservationException>(
            () => Reservation.Create(ChargerId, unalignedStart, durationHours: 2, NowUtc));
    }

    [Fact]
    public void Create_InThePast_ThrowsInvalidReservationException()
    {
        var pastStart = NowUtc.AddMinutes(-30);

        Assert.Throws<InvalidReservationException>(
            () => Reservation.Create(ChargerId, pastStart, durationHours: 1, NowUtc));
    }

    [Fact]
    public void Create_MoreThan14DaysInAdvance_ThrowsInvalidReservationException()
    {
        var exactBoundary = Reservation.Create(ChargerId, NowUtc.AddDays(14), durationHours: 1, NowUtc);
        Assert.Equal(NowUtc.AddDays(14), exactBoundary.StartUtc);

        var tooFarStart = NowUtc.AddDays(14).AddMinutes(30);
        Assert.Throws<InvalidReservationException>(
            () => Reservation.Create(ChargerId, tooFarStart, durationHours: 1, NowUtc));
    }

    [Theory]
    [InlineData(10, 0, 12, 0, false)] // back-to-back before [12:00, 14:00)
    [InlineData(14, 0, 16, 0, false)] // back-to-back after [12:00, 14:00)
    [InlineData(11, 0, 13, 0, true)]  // overlaps start
    [InlineData(13, 0, 15, 0, true)]  // overlaps end
    [InlineData(12, 30, 13, 30, true)] // contained inside
    [InlineData(11, 0, 15, 0, true)]  // encloses existing
    public void OverlapsWith_DistinguishesBackToBackFromOverlappingIntervals(
        int otherStartHour,
        int otherStartMinute,
        int otherEndHour,
        int otherEndMinute,
        bool expectedOverlap)
    {
        var reservation = Reservation.Create(
            ChargerId,
            new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero),
            durationHours: 2,
            NowUtc);

        var otherStart = new DateTimeOffset(2026, 12, 5, otherStartHour, otherStartMinute, 0, TimeSpan.Zero);
        var otherEnd = new DateTimeOffset(2026, 12, 5, otherEndHour, otherEndMinute, 0, TimeSpan.Zero);

        Assert.Equal(expectedOverlap, reservation.OverlapsWith(otherStart, otherEnd));
    }

    [Fact]
    public void Cancel_BeforeStart_MarksReservationAsCancelled()
    {
        var reservation = Reservation.Create(ChargerId, NowUtc.AddHours(2), durationHours: 2, NowUtc);
        var cancelTime = NowUtc.AddHours(1);

        reservation.Cancel(cancelTime);

        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
        Assert.Equal(cancelTime, reservation.CancelledAtUtc);
    }

    [Fact]
    public void Cancel_WhenAlreadyStarted_ThrowsReservationCancellationException()
    {
        var start = NowUtc.AddHours(1);
        var reservation = Reservation.Create(ChargerId, start, durationHours: 2, NowUtc);

        Assert.Throws<ReservationCancellationException>(() => reservation.Cancel(start));
        Assert.Throws<ReservationCancellationException>(() => reservation.Cancel(start.AddMinutes(30)));
    }

    [Fact]
    public void Cancel_WhenAlreadyCancelled_ThrowsReservationCancellationException()
    {
        var reservation = Reservation.Create(ChargerId, NowUtc.AddHours(2), durationHours: 2, NowUtc);
        reservation.Cancel(NowUtc.AddMinutes(30));

        Assert.Throws<ReservationCancellationException>(() => reservation.Cancel(NowUtc.AddHours(1)));
    }
}

