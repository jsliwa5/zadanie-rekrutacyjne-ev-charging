using EvCharging.Modules.EnergyMix.Entities;
using EvCharging.Modules.EnergyMix.Exceptions;
using EvCharging.Modules.EnergyMix.Persistence;
using Microsoft.Extensions.Options;

namespace EvCharging.Modules.EnergyMix.Sync;

public sealed class EnergyMixSyncService(
    IEnergyMixRepository repository,
    ICarbonIntensityClient carbonIntensityClient,
    EnergyMixSyncLock syncLock,
    TimeProvider timeProvider,
    IOptions<CarbonIntensityOptions> options,
    ILogger<EnergyMixSyncService> logger) : IEnergyMixSyncService
{
    public async Task<EnergyMixSyncResult> EnsureFreshDataAsync(CancellationToken cancellationToken = default)
    {
        var cacheTtl = TimeSpan.FromMinutes(Math.Max(1, options.Value.CacheTtlMinutes));
        var failureCooldown = TimeSpan.FromMinutes(Math.Max(0, options.Value.FailureCooldownMinutes));

        var fastPath = await TryResolveFromCacheAsync(cacheTtl, failureCooldown, cancellationToken);
        if (fastPath is not null)
        {
            return fastPath;
        }

        await syncLock.Semaphore.WaitAsync(cancellationToken);
        try
        {
            var doubleCheck = await TryResolveFromCacheAsync(cacheTtl, failureCooldown, cancellationToken);
            if (doubleCheck is not null)
            {
                return doubleCheck;
            }

            var nowUtc = timeProvider.GetUtcNow();
            var (_, todayStartUtc, horizonEndUtc) = UkCalendar.GetThreeDayWindowUtc(nowUtc);
            var syncState = await repository.GetSyncStateAsync(cancellationToken);

            try
            {
                var fetchedSlots = await carbonIntensityClient.GetGenerationMixAsync(
                    todayStartUtc,
                    horizonEndUtc,
                    cancellationToken);

                var validSlots = fetchedSlots
                    .Where(s => s.FromUtc >= todayStartUtc && s.FromUtc < horizonEndUtc)
                    .GroupBy(s => s.FromUtc)
                    .Select(g => g.Last())
                    .ToList();

                if (validSlots.Count == 0)
                {
                    throw new InvalidOperationException("Carbon Intensity API returned no generation mix slots for the requested range.");
                }

                await repository.UpsertSlotsAndCleanupAsync(validSlots, todayStartUtc, nowUtc, cancellationToken);

                logger.LogInformation(
                    "Synchronized {SlotCount} generation mix slots from UK Carbon Intensity API (UK day cutoff: {CutoffUtc}).",
                    validSlots.Count,
                    todayStartUtc);

                return new EnergyMixSyncResult(IsStale: false, LastSyncedAtUtc: nowUtc);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Failed to synchronize generation mix from UK Carbon Intensity API. Falling back to cached snapshot.");

                await TryRecordFailedAttemptAsync(nowUtc, ex.Message, cancellationToken);

                if (await repository.HasSlotsInRangeAsync(todayStartUtc, horizonEndUtc, cancellationToken))
                {
                    return new EnergyMixSyncResult(IsStale: true, syncState?.LastSuccessfulSyncUtc);
                }

                throw new EnergyMixUnavailableException();
            }
        }
        finally
        {
            syncLock.Semaphore.Release();
        }
    }

    private async Task<EnergyMixSyncResult?> TryResolveFromCacheAsync(
        TimeSpan cacheTtl,
        TimeSpan failureCooldown,
        CancellationToken cancellationToken)
    {
        var nowUtc = timeProvider.GetUtcNow();
        var (todayUk, todayStartUtc, horizonEndUtc) = UkCalendar.GetThreeDayWindowUtc(nowUtc);
        var syncState = await repository.GetSyncStateAsync(cancellationToken);

        if (IsFresh(syncState, nowUtc, todayUk, cacheTtl) &&
            await repository.HasSlotsInRangeAsync(todayStartUtc, horizonEndUtc, cancellationToken))
        {
            return new EnergyMixSyncResult(IsStale: false, syncState!.LastSuccessfulSyncUtc);
        }

        if (IsInFailureCooldown(syncState, nowUtc, failureCooldown))
        {
            if (await repository.HasSlotsInRangeAsync(todayStartUtc, horizonEndUtc, cancellationToken))
            {
                return new EnergyMixSyncResult(IsStale: true, syncState!.LastSuccessfulSyncUtc);
            }

            throw new EnergyMixUnavailableException();
        }

        return null;
    }

    private static bool IsFresh(
        EnergyMixSyncState? syncState,
        DateTimeOffset nowUtc,
        DateOnly todayUk,
        TimeSpan cacheTtl) =>
        syncState?.LastSuccessfulSyncUtc is { } lastSync &&
        nowUtc - lastSync < cacheTtl &&
        UkCalendar.GetUkDate(lastSync) == todayUk;

    private static bool IsInFailureCooldown(
        EnergyMixSyncState? syncState,
        DateTimeOffset nowUtc,
        TimeSpan failureCooldown) =>
        failureCooldown > TimeSpan.Zero &&
        !string.IsNullOrEmpty(syncState?.LastError) &&
        syncState.LastAttemptUtc is { } lastAttempt &&
        nowUtc - lastAttempt < failureCooldown;

    private async Task TryRecordFailedAttemptAsync(
        DateTimeOffset attemptAtUtc,
        string error,
        CancellationToken cancellationToken)
    {
        try
        {
            await repository.RecordFailedSyncAttemptAsync(attemptAtUtc, error, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not persist failed sync attempt metadata.");
        }
    }
}
