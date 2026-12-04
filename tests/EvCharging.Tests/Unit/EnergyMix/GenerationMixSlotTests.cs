using EvCharging.Modules.EnergyMix.Entities;

namespace EvCharging.Tests.Unit.EnergyMix;

public sealed class GenerationMixSlotTests
{
    [Fact]
    public void Create_ComputesCleanEnergyPercent_FromExactCleanSourcesOnly()
    {
        var from = new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
        var to = from.AddMinutes(30);

        var slot = GenerationMixSlot.Create(
            fromUtc: from,
            toUtc: to,
            biomass: 4.5m,
            coal: 1.5m,
            imports: 3.0m,
            gas: 38.0m,
            nuclear: 19.8m,
            other: 0.2m,
            hydro: 1.2m,
            solar: 5.3m,
            wind: 26.5m);

        // biomass (4.5) + nuclear (19.8) + hydro (1.2) + solar (5.3) + wind (26.5) = 57.3
        Assert.Equal(57.3m, slot.CleanEnergyPercent);
    }

    [Fact]
    public void Create_NormalizesNonUtcTimestampsToUtc()
    {
        var fromBst = new DateTimeOffset(2026, 7, 10, 13, 0, 0, TimeSpan.FromHours(1));
        var toBst = new DateTimeOffset(2026, 7, 10, 13, 30, 0, TimeSpan.FromHours(1));
        var syncedOffset = new DateTimeOffset(2026, 7, 10, 14, 0, 0, TimeSpan.FromHours(2));

        var slot = GenerationMixSlot.Create(
            fromBst, toBst, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 100m, syncedOffset);

        Assert.Equal(TimeSpan.Zero, slot.FromUtc.Offset);
        Assert.Equal(TimeSpan.Zero, slot.ToUtc.Offset);
        Assert.Equal(TimeSpan.Zero, slot.SyncedAtUtc.Offset);
        Assert.Equal(new DateTimeOffset(2026, 7, 10, 12, 0, 0, TimeSpan.Zero), slot.FromUtc);
        Assert.Equal(new DateTimeOffset(2026, 7, 10, 12, 30, 0, TimeSpan.Zero), slot.ToUtc);
        Assert.Equal(new DateTimeOffset(2026, 7, 10, 12, 0, 0, TimeSpan.Zero), slot.SyncedAtUtc);
    }
}

