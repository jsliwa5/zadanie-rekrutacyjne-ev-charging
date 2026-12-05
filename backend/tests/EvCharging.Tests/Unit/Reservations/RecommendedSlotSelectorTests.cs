using EvCharging.Modules.EnergyMix.Contracts;
using EvCharging.Modules.Reservations.Entities;
using EvCharging.Modules.Reservations.Features.Reservations.GetRecommendedSlot;

namespace EvCharging.Tests.Unit.Reservations;

public sealed class RecommendedSlotSelectorTests
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private static readonly Charger Whitehall = Charger.Create(
        Guid.Parse("20000000-0000-0000-0000-000000000001"),
        "Westminster Whitehall Hub",
        "Westminster",
        "45 Whitehall, London SW1A 2BX",
        latitude: 51.5045,
        longitude: -0.1260);

    private static readonly Charger Greenwich = Charger.Create(
        Guid.Parse("20000000-0000-0000-0000-000000000006"),
        "Greenwich Peninsula SuperHub",
        "Greenwich",
        "Peninsula Square, London SE10 0DX",
        latitude: 51.5009,
        longitude: 0.0032);

    [Fact]
    public void SelectBestWindow_ReturnsCleanestWindowWithRoundedAverage()
    {
        var chargers = RecommendedSlotSelector.OrderChargers([Whitehall], userLat: null, userLng: null);
        var windows = new List<CandidateChargingWindow>
        {
            new(NowUtc.AddHours(1), NowUtc.AddHours(4), 300.10m / 6m), // 50.0166...
            new(NowUtc.AddHours(2), NowUtc.AddHours(5), 300.14m / 6m), // 50.0233... -> exact winner
            new(NowUtc.AddHours(3), NowUtc.AddHours(6), 45.00m)
        };

        var result = RecommendedSlotSelector.SelectBestWindow(windows, chargers, activeReservations: []);

        Assert.NotNull(result);
        Assert.Equal(NowUtc.AddHours(2), result.StartUtc);
        Assert.Equal(NowUtc.AddHours(5), result.EndUtc);
        Assert.Equal(50.02m, result.AverageCleanEnergyPercent);
        Assert.Equal(Whitehall.Id, result.SuggestedCharger.Id);
        Assert.Empty(result.OtherAvailableChargers);
    }

    [Fact]
    public void SelectBestWindow_WhenCleanestWindowIsFullyBooked_SkipsToNextCleanestAvailableWindow()
    {
        var chargers = RecommendedSlotSelector.OrderChargers([Whitehall, Greenwich], userLat: null, userLng: null);
        var cleanestStart = NowUtc.AddHours(2);
        var secondBestStart = NowUtc.AddHours(5);

        var windows = new List<CandidateChargingWindow>
        {
            new(cleanestStart, cleanestStart.AddHours(2), 88.5m),
            new(secondBestStart, secondBestStart.AddHours(2), 74.0m)
        };

        var reservations = new List<Reservation>
        {
            Reservation.Create(Whitehall.Id, cleanestStart, durationHours: 2, NowUtc),
            Reservation.Create(Greenwich.Id, cleanestStart.AddHours(1), durationHours: 2, NowUtc)
        };

        var result = RecommendedSlotSelector.SelectBestWindow(windows, chargers, reservations);

        Assert.NotNull(result);
        Assert.Equal(secondBestStart, result.StartUtc);
        Assert.Equal(74.0m, result.AverageCleanEnergyPercent);
    }

    [Fact]
    public void SelectBestWindow_WhenOneChargerIsBookedInCleanestWindow_SelectsOtherFreeChargerInSameWindow()
    {
        var chargers = RecommendedSlotSelector.OrderChargers([Whitehall, Greenwich], userLat: null, userLng: null);
        var cleanestStart = NowUtc.AddHours(2);

        var windows = new List<CandidateChargingWindow>
        {
            new(cleanestStart, cleanestStart.AddHours(2), 90.0m),
            new(NowUtc.AddHours(5), NowUtc.AddHours(7), 70.0m)
        };

        var reservations = new List<Reservation>
        {
            Reservation.Create(Greenwich.Id, cleanestStart, durationHours: 2, NowUtc)
        };

        var result = RecommendedSlotSelector.SelectBestWindow(windows, chargers, reservations);

        Assert.NotNull(result);
        Assert.Equal(cleanestStart, result.StartUtc);
        Assert.Equal(Whitehall.Id, result.SuggestedCharger.Id);
        Assert.Empty(result.OtherAvailableChargers);
    }

    [Fact]
    public void SelectBestWindow_OnCleanEnergyTieAcrossWindows_PrefersWindowWithCloserCharger()
    {
        // User near Trafalgar Square (~0.35 km from Whitehall, ~9 km from Greenwich)
        var orderedChargers = RecommendedSlotSelector.OrderChargers(
            [Greenwich, Whitehall],
            userLat: 51.5080,
            userLng: -0.1281);

        var earlierTiedStart = NowUtc.AddHours(2);
        var laterTiedStart = NowUtc.AddHours(5);

        var windows = new List<CandidateChargingWindow>
        {
            new(earlierTiedStart, earlierTiedStart.AddHours(2), 80.0m),
            new(laterTiedStart, laterTiedStart.AddHours(2), 80.0m)
        };

        // Closer charger (Whitehall) is busy in the earlier window, free in the later tied window.
        var reservations = new List<Reservation>
        {
            Reservation.Create(Whitehall.Id, earlierTiedStart, durationHours: 2, NowUtc)
        };

        var result = RecommendedSlotSelector.SelectBestWindow(windows, orderedChargers, reservations);

        Assert.NotNull(result);
        Assert.Equal(laterTiedStart, result.StartUtc);
        Assert.Equal(Whitehall.Id, result.SuggestedCharger.Id);
        var other = Assert.Single(result.OtherAvailableChargers);
        Assert.Equal(Greenwich.Id, other.Id);
        Assert.True(result.SuggestedCharger.DistanceKm < other.DistanceKm);
    }

    [Fact]
    public void SelectBestWindow_IgnoresCancelledReservations()
    {
        var chargers = RecommendedSlotSelector.OrderChargers([Whitehall], userLat: null, userLng: null);
        var cleanestStart = NowUtc.AddHours(2);

        var windows = new List<CandidateChargingWindow>
        {
            new(cleanestStart, cleanestStart.AddHours(2), 92.0m),
            new(NowUtc.AddHours(5), NowUtc.AddHours(7), 60.0m)
        };

        var cancelled = Reservation.Create(Whitehall.Id, cleanestStart, durationHours: 2, NowUtc);
        cancelled.Cancel(NowUtc.AddMinutes(30));

        var result = RecommendedSlotSelector.SelectBestWindow(windows, chargers, [cancelled]);

        Assert.NotNull(result);
        Assert.Equal(cleanestStart, result.StartUtc);
        Assert.Equal(Whitehall.Id, result.SuggestedCharger.Id);
    }

    [Fact]
    public void SelectBestWindow_WhenAllWindowsAreFullyBooked_ReturnsNull()
    {
        var chargers = RecommendedSlotSelector.OrderChargers([Whitehall], userLat: null, userLng: null);
        var window1Start = NowUtc.AddHours(1);
        var window2Start = NowUtc.AddHours(3);

        var windows = new List<CandidateChargingWindow>
        {
            new(window1Start, window1Start.AddHours(2), 80.0m),
            new(window2Start, window2Start.AddHours(2), 75.0m)
        };

        var reservations = new List<Reservation>
        {
            Reservation.Create(Whitehall.Id, window1Start, durationHours: 4, NowUtc)
        };

        var result = RecommendedSlotSelector.SelectBestWindow(windows, chargers, reservations);

        Assert.Null(result);
    }
}

