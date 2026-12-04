using EvCharging.Modules.EnergyMix.Entities;
using EvCharging.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EvCharging.Modules.EnergyMix.Persistence;

public sealed class EfEnergyMixRepository(AppDbContext dbContext) : IEnergyMixRepository
{
    public async Task<IReadOnlyList<GenerationMixSlot>> GetSlotsAsync(
        DateTimeOffset fromInclusiveUtc,
        DateTimeOffset toExclusiveUtc,
        CancellationToken cancellationToken = default)
    {
        var from = fromInclusiveUtc.ToUniversalTime();
        var to = toExclusiveUtc.ToUniversalTime();

        return await dbContext.GenerationMixSlots
            .AsNoTracking()
            .Where(s => s.FromUtc >= from && s.FromUtc < to)
            .OrderBy(s => s.FromUtc)
            .ToListAsync(cancellationToken);
    }

    public Task<EnergyMixSyncState?> GetSyncStateAsync(CancellationToken cancellationToken = default) =>
        dbContext.EnergyMixSyncStates
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == EnergyMixSyncState.SingletonId, cancellationToken);

    public Task<bool> HasAnySlotsAsync(CancellationToken cancellationToken = default) =>
        dbContext.GenerationMixSlots
            .AsNoTracking()
            .AnyAsync(cancellationToken);

    public async Task UpsertSlotsAndCleanupAsync(
        IReadOnlyCollection<GenerationMixSlot> slots,
        DateTimeOffset cleanupBeforeUtc,
        DateTimeOffset syncedAtUtc,
        CancellationToken cancellationToken = default)
    {
        var cutoff = cleanupBeforeUtc.ToUniversalTime();
        var syncedAt = syncedAtUtc.ToUniversalTime();

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        foreach (var slot in slots)
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO generation_mix_slots (
                    from_utc, to_utc, biomass, coal, imports, gas, nuclear, other, hydro, solar, wind, clean_energy_percent, synced_at_utc
                )
                VALUES (
                    {slot.FromUtc}, {slot.ToUtc}, {slot.Biomass}, {slot.Coal}, {slot.Imports}, {slot.Gas},
                    {slot.Nuclear}, {slot.Other}, {slot.Hydro}, {slot.Solar}, {slot.Wind}, {slot.CleanEnergyPercent}, {syncedAt}
                )
                ON CONFLICT (from_utc) DO UPDATE SET
                    to_utc = EXCLUDED.to_utc,
                    biomass = EXCLUDED.biomass,
                    coal = EXCLUDED.coal,
                    imports = EXCLUDED.imports,
                    gas = EXCLUDED.gas,
                    nuclear = EXCLUDED.nuclear,
                    other = EXCLUDED.other,
                    hydro = EXCLUDED.hydro,
                    solar = EXCLUDED.solar,
                    wind = EXCLUDED.wind,
                    clean_energy_percent = EXCLUDED.clean_energy_percent,
                    synced_at_utc = EXCLUDED.synced_at_utc
                """, cancellationToken);
        }

        await dbContext.GenerationMixSlots
            .Where(s => s.FromUtc < cutoff)
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO energy_mix_sync_state (id, last_successful_sync_utc, last_attempt_utc, last_error)
            VALUES ({EnergyMixSyncState.SingletonId}, {syncedAt}, {syncedAt}, NULL)
            ON CONFLICT (id) DO UPDATE SET
                last_successful_sync_utc = EXCLUDED.last_successful_sync_utc,
                last_attempt_utc = EXCLUDED.last_attempt_utc,
                last_error = NULL
            """, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task RecordFailedSyncAttemptAsync(
        DateTimeOffset attemptAtUtc,
        string error,
        CancellationToken cancellationToken = default)
    {
        var attemptAt = attemptAtUtc.ToUniversalTime();
        var truncatedError = error.Length > 1000 ? error[..1000] : error;

        await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO energy_mix_sync_state (id, last_successful_sync_utc, last_attempt_utc, last_error)
            VALUES ({EnergyMixSyncState.SingletonId}, NULL, {attemptAt}, {truncatedError})
            ON CONFLICT (id) DO UPDATE SET
                last_attempt_utc = EXCLUDED.last_attempt_utc,
                last_error = EXCLUDED.last_error
            """, cancellationToken);
    }
}

