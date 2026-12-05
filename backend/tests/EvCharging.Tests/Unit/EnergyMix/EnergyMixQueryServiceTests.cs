using EvCharging.Modules.EnergyMix;
using EvCharging.Modules.EnergyMix.Entities;
using EvCharging.Modules.EnergyMix.Persistence;
using EvCharging.Modules.EnergyMix.Sync;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace EvCharging.Tests.Unit.EnergyMix;

public sealed class EnergyMixQueryServiceTests
{
    [Fact]
    public async Task GetCandidateWindowsAsync_QueriesRolling48HourHorizonFromNow()
    {
        var nowUtc = new DateTimeOffset(2026, 12, 5, 10, 15, 0, TimeSpan.Zero);
        var expectedHorizonEndUtc = nowUtc.AddHours(48);

        var syncService = Substitute.For<IEnergyMixSyncService>();
        var repository = Substitute.For<IEnergyMixRepository>();
        var timeProvider = new FakeTimeProvider(nowUtc);

        syncService.EnsureFreshDataAsync(Arg.Any<CancellationToken>())
            .Returns(new EnergyMixSyncResult(IsStale: false, LastSyncedAtUtc: nowUtc));

        var firstSlotStart = new DateTimeOffset(2026, 12, 5, 10, 30, 0, TimeSpan.Zero);
        repository.GetSlotsAsync(nowUtc, expectedHorizonEndUtc, Arg.Any<CancellationToken>())
            .Returns(
            [
                GenerationMixSlot.Create(firstSlotStart, firstSlotStart.AddMinutes(30), 0m, 0m, 0m, 40m, 0m, 0m, 0m, 0m, 60m),
                GenerationMixSlot.Create(firstSlotStart.AddMinutes(30), firstSlotStart.AddHours(1), 0m, 0m, 0m, 20m, 0m, 0m, 0m, 0m, 80m)
            ]);

        var sut = new EnergyMixQueryService(syncService, repository, timeProvider);

        var result = await sut.GetCandidateWindowsAsync(durationHours: 1);

        var window = Assert.Single(result.Windows);
        Assert.Equal(firstSlotStart, window.StartUtc);
        Assert.Equal(firstSlotStart.AddHours(1), window.EndUtc);
        Assert.Equal(70m, window.AverageCleanEnergyPercent);
        await repository.Received(1).GetSlotsAsync(nowUtc, expectedHorizonEndUtc, Arg.Any<CancellationToken>());
    }
}

