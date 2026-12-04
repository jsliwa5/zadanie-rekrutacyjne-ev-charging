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
        var nowUtc = timeProvider.GetUtcNow().ToUniversalTime();
        var cacheTtl = TimeSpan.FromMinutes(Math.Max(1, options.Value.CacheTtlMinutes));

        var syncState = await repository.GetSyncStateAsync(cancellationToken);
        if (IsFresh(syncState, nowUtc, cacheTtl) && await repository.HasAnySlotsAsync(cancellationToken))
        {
            return new EnergyMixSyncResult(IsStale: false, syncState!.LastSuccessfulSyncUtc);
        }

        await syncLock.Semaphore.WaitAsync(cancellationToken);
        try
        {
            nowUtc = timeProvider.GetUtcNow().ToUniversalTime();
            syncState = await repository.GetSyncStateAsync(cancellationToken);

            if (IsFresh(syncState, nowUtc, cacheTtl) && await repository.HasAnySlotsAsync(cancellationToken))
            {
                return new EnergyMixSyncResult(IsStale: false, syncState!.LastSuccessfulSyncUtc);
            }

            var todayMidnightUtc = new DateTimeOffset(nowUtc.Year, nowUtc.Month, nowUtc.Day, 0, 0, 0, TimeSpan.Zero);
            var horizonEndUtc = todayMidnightUtc.AddDays(3);

            try
            {
                var fetchedSlots = await carbonIntensityClient.GetGenerationMixAsync(
                    todayMidnightUtc,
                    horizonEndUtc,
                    cancellationToken);

                var validSlots = fetchedSlots
                    .Where(s => s.FromUtc >= todayMidnightUtc && s.FromUtc < horizonEndUtc)
                    .GroupBy(s => s.FromUtc)
                    .Select(g => g.Last())
                    .ToList();

                if (validSlots.Count == 0)
                {
                    throw new InvalidOperationException("Carbon Intensity API returned no generation mix slots for the requested range.");
                }

                await repository.UpsertSlotsAndCleanupAsync(validSlots, todayMidnightUtc, nowUtc, cancellationToken);

                logger.LogInformation(
                    "Synchronized {SlotCount} generation mix slots from UK Carbon Intensity API (cutoff: {CutoffUtc}).",
                    validSlots.Count,
                    todayMidnightUtc);

                return new EnergyMixSyncResult(IsStale: false, LastSyncedAtUtc: nowUtc);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Failed to synchronize generation mix from UK Carbon Intensity API. Falling back to cached snapshot.");

                await TryRecordFailedAttemptAsync(nowUtc, ex.Message, cancellationToken);

                if (await repository.HasAnySlotsAsync(cancellationToken))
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

    private static bool IsFresh(EnergyMixSyncState? syncState, DateTimeOffset nowUtc, TimeSpan cacheTtl) =>
        syncState?.LastSuccessfulSyncUtc is { } lastSync && nowUtc - lastSync < cacheTtl;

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

