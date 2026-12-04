using EvCharging.Modules.EnergyMix.Entities;
using EvCharging.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace EvCharging.Modules.EnergyMix.Persistence;

public sealed class EfEnergyMixRepository(AppDbContext dbContext) : IEnergyMixRepository
{
    private const string BatchUpsertSql = """
        INSERT INTO generation_mix_slots (
            from_utc, to_utc, biomass, coal, imports, gas, nuclear, other, hydro, solar, wind, clean_energy_percent, synced_at_utc
        )
        SELECT u.from_utc, u.to_utc, u.biomass, u.coal, u.imports, u.gas, u.nuclear, u.other, u.hydro, u.solar, u.wind, u.clean_energy_percent, @synced_at_utc
        FROM unnest(
            @from_utc, @to_utc, @biomass, @coal, @imports, @gas, @nuclear, @other, @hydro, @solar, @wind, @clean_energy_percent
        ) AS u(from_utc, to_utc, biomass, coal, imports, gas, nuclear, other, hydro, solar, wind, clean_energy_percent)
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
        """;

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

    public Task<bool> HasSlotsInRangeAsync(
        DateTimeOffset fromInclusiveUtc,
        DateTimeOffset toExclusiveUtc,
        CancellationToken cancellationToken = default)
    {
        var from = fromInclusiveUtc.ToUniversalTime();
        var to = toExclusiveUtc.ToUniversalTime();

        return dbContext.GenerationMixSlots
            .AsNoTracking()
            .AnyAsync(s => s.FromUtc >= from && s.FromUtc < to, cancellationToken);
    }

    public async Task UpsertSlotsAndCleanupAsync(
        IReadOnlyCollection<GenerationMixSlot> slots,
        DateTimeOffset cleanupBeforeUtc,
        DateTimeOffset syncedAtUtc,
        CancellationToken cancellationToken = default)
    {
        var cutoff = cleanupBeforeUtc.ToUniversalTime();
        var syncedAt = syncedAtUtc.ToUniversalTime();

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        if (slots.Count > 0)
        {
            var slotList = slots as IList<GenerationMixSlot> ?? slots.ToList();
            var parameters = new object[]
            {
                CreateArrayParam("@from_utc", NpgsqlDbType.TimestampTz, slotList.Select(s => s.FromUtc.ToUniversalTime()).ToArray()),
                CreateArrayParam("@to_utc", NpgsqlDbType.TimestampTz, slotList.Select(s => s.ToUtc.ToUniversalTime()).ToArray()),
                CreateArrayParam("@biomass", NpgsqlDbType.Numeric, slotList.Select(s => s.Biomass).ToArray()),
                CreateArrayParam("@coal", NpgsqlDbType.Numeric, slotList.Select(s => s.Coal).ToArray()),
                CreateArrayParam("@imports", NpgsqlDbType.Numeric, slotList.Select(s => s.Imports).ToArray()),
                CreateArrayParam("@gas", NpgsqlDbType.Numeric, slotList.Select(s => s.Gas).ToArray()),
                CreateArrayParam("@nuclear", NpgsqlDbType.Numeric, slotList.Select(s => s.Nuclear).ToArray()),
                CreateArrayParam("@other", NpgsqlDbType.Numeric, slotList.Select(s => s.Other).ToArray()),
                CreateArrayParam("@hydro", NpgsqlDbType.Numeric, slotList.Select(s => s.Hydro).ToArray()),
                CreateArrayParam("@solar", NpgsqlDbType.Numeric, slotList.Select(s => s.Solar).ToArray()),
                CreateArrayParam("@wind", NpgsqlDbType.Numeric, slotList.Select(s => s.Wind).ToArray()),
                CreateArrayParam("@clean_energy_percent", NpgsqlDbType.Numeric, slotList.Select(s => s.CleanEnergyPercent).ToArray()),
                new NpgsqlParameter("@synced_at_utc", NpgsqlDbType.TimestampTz) { Value = syncedAt }
            };

            await dbContext.Database.ExecuteSqlRawAsync(BatchUpsertSql, parameters, cancellationToken);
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

    private static NpgsqlParameter CreateArrayParam<T>(string name, NpgsqlDbType elementType, T[] values) =>
        new(name, NpgsqlDbType.Array | elementType) { Value = values };
}
