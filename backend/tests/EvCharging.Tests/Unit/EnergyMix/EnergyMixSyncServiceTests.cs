using EvCharging.Modules.EnergyMix.Entities;
using EvCharging.Modules.EnergyMix.Exceptions;
using EvCharging.Modules.EnergyMix.Persistence;
using EvCharging.Modules.EnergyMix.Sync;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace EvCharging.Tests.Unit.EnergyMix;

public sealed class EnergyMixSyncServiceTests : IDisposable
{
    private readonly IEnergyMixRepository _repository = Substitute.For<IEnergyMixRepository>();
    private readonly ICarbonIntensityClient _client = Substitute.For<ICarbonIntensityClient>();
    private readonly EnergyMixSyncLock _syncLock = new();
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 12, 4, 14, 0, 0, TimeSpan.Zero));

    private EnergyMixSyncService CreateSut(int failureCooldownMinutes = 2) =>
        new(
            _repository,
            _client,
            _syncLock,
            _timeProvider,
            Options.Create(new CarbonIntensityOptions
            {
                FailureCooldownMinutes = failureCooldownMinutes
            }),
            NullLogger<EnergyMixSyncService>.Instance);

    [Fact]
    public async Task EnsureFreshDataAsync_WhenCacheIsFreshInSameHalfHourSlotAndHasSlots_DoesNotCallApi()
    {
        _timeProvider.SetUtcNow(new DateTimeOffset(2026, 12, 4, 14, 20, 0, TimeSpan.Zero));
        var lastSync = new DateTimeOffset(2026, 12, 4, 14, 5, 0, TimeSpan.Zero);

        _repository.GetSyncStateAsync(Arg.Any<CancellationToken>())
            .Returns(new EnergyMixSyncState { LastSuccessfulSyncUtc = lastSync, LastAttemptUtc = lastSync });
        _repository.HasSlotsInRangeAsync(Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(true);

        var result = await CreateSut().EnsureFreshDataAsync();

        Assert.False(result.IsStale);
        Assert.Equal(lastSync, result.LastSyncedAtUtc);
        await _client.DidNotReceive().GetGenerationMixAsync(
            Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureFreshDataAsync_WhenHalfHourBoundaryPassed_RefreshesEvenIfLessThan30MinutesElapsed()
    {
        // Last sync at 14:29Z; now is 14:30Z -> new 30-min settlement period, must refresh immediately.
        var lastSync = new DateTimeOffset(2026, 12, 4, 14, 29, 0, TimeSpan.Zero);
        var nowUtc = new DateTimeOffset(2026, 12, 4, 14, 30, 0, TimeSpan.Zero);
        _timeProvider.SetUtcNow(nowUtc);

        var todayMidnightUtc = new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero);
        var horizonEndUtc = new DateTimeOffset(2026, 12, 7, 0, 0, 0, TimeSpan.Zero);

        _repository.GetSyncStateAsync(Arg.Any<CancellationToken>())
            .Returns(new EnergyMixSyncState { LastSuccessfulSyncUtc = lastSync, LastAttemptUtc = lastSync });
        _repository.HasSlotsInRangeAsync(todayMidnightUtc, horizonEndUtc, Arg.Any<CancellationToken>())
            .Returns(true);
        _client.GetGenerationMixAsync(todayMidnightUtc, horizonEndUtc, Arg.Any<CancellationToken>())
            .Returns([CreateSlot(nowUtc, 65m)]);

        var result = await CreateSut().EnsureFreshDataAsync();

        Assert.False(result.IsStale);
        Assert.Equal(nowUtc, result.LastSyncedAtUtc);
        await _client.Received(1).GetGenerationMixAsync(todayMidnightUtc, horizonEndUtc, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureFreshDataAsync_WhenCacheExpired_FiltersYesterdayBoundarySlotAndCleansOnlyBeforeTodayUkMidnight()
    {
        var nowUtc = _timeProvider.GetUtcNow(); // 2026-12-04 14:00Z
        var todayMidnightUtc = new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero);
        var horizonEndUtc = new DateTimeOffset(2026, 12, 7, 0, 0, 0, TimeSpan.Zero);

        var staleSync = nowUtc.AddMinutes(-45);
        _repository.GetSyncStateAsync(Arg.Any<CancellationToken>())
            .Returns(new EnergyMixSyncState { LastSuccessfulSyncUtc = staleSync, LastAttemptUtc = staleSync });
        _repository.HasSlotsInRangeAsync(todayMidnightUtc, horizonEndUtc, Arg.Any<CancellationToken>())
            .Returns(true);

        var apiSlots = new List<GenerationMixSlot>
        {
            CreateSlot(todayMidnightUtc.AddMinutes(-30), 30m), // boundary slot from yesterday 23:30Z -> must be excluded
            CreateSlot(todayMidnightUtc, 40m),                 // today's past slot 00:00Z -> must be kept
            CreateSlot(nowUtc, 75m)                            // current slot 14:00Z -> must be kept
        };

        _client.GetGenerationMixAsync(todayMidnightUtc, horizonEndUtc, Arg.Any<CancellationToken>())
            .Returns(apiSlots);

        IReadOnlyCollection<GenerationMixSlot>? savedSlots = null;
        DateTimeOffset capturedCutoff = default;
        await _repository.UpsertSlotsAndCleanupAsync(
            Arg.Do<IReadOnlyCollection<GenerationMixSlot>>(s => savedSlots = s),
            Arg.Do<DateTimeOffset>(c => capturedCutoff = c),
            Arg.Any<DateTimeOffset>(),
            Arg.Any<CancellationToken>());

        var result = await CreateSut().EnsureFreshDataAsync();

        Assert.False(result.IsStale);
        Assert.Equal(nowUtc, result.LastSyncedAtUtc);
        Assert.Equal(todayMidnightUtc, capturedCutoff);
        Assert.NotNull(savedSlots);
        Assert.Equal(2, savedSlots!.Count);
        Assert.DoesNotContain(savedSlots, s => s.FromUtc < todayMidnightUtc);
        Assert.Contains(savedSlots, s => s.FromUtc == todayMidnightUtc);
    }

    [Fact]
    public async Task EnsureFreshDataAsync_ConcurrentCallsOnColdCache_CallsApiOnlyOnce()
    {
        const int callerCount = 5;
        var nowUtc = _timeProvider.GetUtcNow();
        var todayMidnightUtc = new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero);
        var horizonEndUtc = new DateTimeOffset(2026, 12, 7, 0, 0, 0, TimeSpan.Zero);

        EnergyMixSyncState? state = null;
        var hasSlots = false;
        using var allEnteredFastPath = new CountdownEvent(callerCount);
        var clientStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseClient = new TaskCompletionSource<IReadOnlyList<GenerationMixSlot>>(TaskCreationOptions.RunContinuationsAsynchronously);

        _repository.GetSyncStateAsync(Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                if (!allEnteredFastPath.IsSet)
                {
                    allEnteredFastPath.Signal();
                }

                return Task.FromResult(state);
            });

        _repository.HasSlotsInRangeAsync(Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(hasSlots));

        _repository.UpsertSlotsAndCleanupAsync(
                Arg.Any<IReadOnlyCollection<GenerationMixSlot>>(),
                Arg.Any<DateTimeOffset>(),
                Arg.Any<DateTimeOffset>(),
                Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var syncedAt = call.ArgAt<DateTimeOffset>(2);
                state = new EnergyMixSyncState { LastSuccessfulSyncUtc = syncedAt, LastAttemptUtc = syncedAt };
                hasSlots = true;
                return Task.CompletedTask;
            });

        _client.GetGenerationMixAsync(todayMidnightUtc, horizonEndUtc, Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                clientStarted.TrySetResult();
                return releaseClient.Task;
            });

        var sut = CreateSut();
        var tasks = Enumerable.Range(0, callerCount)
            .Select(_ => Task.Run(() => sut.EnsureFreshDataAsync()))
            .ToArray();

        await clientStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(allEnteredFastPath.Wait(TimeSpan.FromSeconds(5)));

        releaseClient.SetResult([CreateSlot(nowUtc, 80m)]);

        var results = await Task.WhenAll(tasks);

        Assert.All(results, r =>
        {
            Assert.False(r.IsStale);
            Assert.Equal(nowUtc, r.LastSyncedAtUtc);
        });

        await _client.Received(1).GetGenerationMixAsync(
            todayMidnightUtc, horizonEndUtc, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureFreshDataAsync_WhenApiFailsAndCachedSlotsExistInRange_ReturnsStaleAndRecordsAttempt()
    {
        var lastSync = _timeProvider.GetUtcNow().AddHours(-2);
        _repository.GetSyncStateAsync(Arg.Any<CancellationToken>())
            .Returns(new EnergyMixSyncState { LastSuccessfulSyncUtc = lastSync, LastAttemptUtc = lastSync });
        _repository.HasSlotsInRangeAsync(Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(true);
        _client.GetGenerationMixAsync(Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Upstream 503"));

        var result = await CreateSut().EnsureFreshDataAsync();

        Assert.True(result.IsStale);
        Assert.Equal(lastSync, result.LastSyncedAtUtc);
        await _repository.Received(1).RecordFailedSyncAttemptAsync(
            _timeProvider.GetUtcNow(),
            Arg.Is<string>(msg => msg.Contains("Upstream 503")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureFreshDataAsync_DuringFailureCooldownWithCachedSlots_ReturnsStaleWithoutCallingApi()
    {
        var nowUtc = _timeProvider.GetUtcNow();
        var lastSync = nowUtc.AddHours(-1);
        var lastFailedAttempt = nowUtc.AddMinutes(-1); // within 2-minute cooldown

        _repository.GetSyncStateAsync(Arg.Any<CancellationToken>())
            .Returns(new EnergyMixSyncState
            {
                LastSuccessfulSyncUtc = lastSync,
                LastAttemptUtc = lastFailedAttempt,
                LastError = "Timeout"
            });
        _repository.HasSlotsInRangeAsync(Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(true);

        var result = await CreateSut(failureCooldownMinutes: 2).EnsureFreshDataAsync();

        Assert.True(result.IsStale);
        Assert.Equal(lastSync, result.LastSyncedAtUtc);
        await _client.DidNotReceive().GetGenerationMixAsync(
            Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureFreshDataAsync_DuringFailureCooldownWithColdCache_ThrowsImmediatelyWithoutCallingApi()
    {
        var nowUtc = _timeProvider.GetUtcNow();
        var lastFailedAttempt = nowUtc.AddMinutes(-1); // within 2-minute cooldown

        _repository.GetSyncStateAsync(Arg.Any<CancellationToken>())
            .Returns(new EnergyMixSyncState
            {
                LastSuccessfulSyncUtc = null,
                LastAttemptUtc = lastFailedAttempt,
                LastError = "Timeout"
            });
        _repository.HasSlotsInRangeAsync(Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(false);

        await Assert.ThrowsAsync<EnergyMixUnavailableException>(
            () => CreateSut(failureCooldownMinutes: 2).EnsureFreshDataAsync());

        await _client.DidNotReceive().GetGenerationMixAsync(
            Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureFreshDataAsync_AfterFailureCooldownExpires_RetriesApiAndRecovers()
    {
        var nowUtc = _timeProvider.GetUtcNow();
        var lastSync = nowUtc.AddHours(-1);
        var lastFailedAttempt = nowUtc.AddMinutes(-3); // past 2-minute cooldown

        _repository.GetSyncStateAsync(Arg.Any<CancellationToken>())
            .Returns(new EnergyMixSyncState
            {
                LastSuccessfulSyncUtc = lastSync,
                LastAttemptUtc = lastFailedAttempt,
                LastError = "Timeout"
            });
        _repository.HasSlotsInRangeAsync(Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(true);
        _client.GetGenerationMixAsync(Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns([CreateSlot(nowUtc, 70m)]);

        var result = await CreateSut(failureCooldownMinutes: 2).EnsureFreshDataAsync();

        Assert.False(result.IsStale);
        Assert.Equal(nowUtc, result.LastSyncedAtUtc);
        await _client.Received(1).GetGenerationMixAsync(
            Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureFreshDataAsync_WhenApiFailsAndNoSlotsExistInRange_ThrowsEnergyMixUnavailableException()
    {
        _repository.GetSyncStateAsync(Arg.Any<CancellationToken>()).Returns((EnergyMixSyncState?)null);
        _repository.HasSlotsInRangeAsync(Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(false);
        _client.GetGenerationMixAsync(Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        await Assert.ThrowsAsync<EnergyMixUnavailableException>(() => CreateSut().EnsureFreshDataAsync());
    }

    [Fact]
    public async Task EnsureFreshDataAsync_WhenApiReturnsEmptyAndNoCachedSlots_ThrowsEnergyMixUnavailableException()
    {
        _repository.GetSyncStateAsync(Arg.Any<CancellationToken>()).Returns((EnergyMixSyncState?)null);
        _repository.HasSlotsInRangeAsync(Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(false);
        _client.GetGenerationMixAsync(Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns([]);

        await Assert.ThrowsAsync<EnergyMixUnavailableException>(() => CreateSut().EnsureFreshDataAsync());
    }

    private static GenerationMixSlot CreateSlot(DateTimeOffset fromUtc, decimal windPercent) =>
        GenerationMixSlot.Create(
            fromUtc,
            fromUtc.AddMinutes(30),
            0m, 0m, 0m, 100m - windPercent, 0m, 0m, 0m, 0m, windPercent);

    public void Dispose() => _syncLock.Dispose();
}

