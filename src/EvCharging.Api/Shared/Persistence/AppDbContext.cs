using EvCharging.Modules.EnergyMix.Entities;
using Microsoft.EntityFrameworkCore;

namespace EvCharging.Shared.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<GenerationMixSlot> GenerationMixSlots => Set<GenerationMixSlot>();
    public DbSet<EnergyMixSyncState> EnergyMixSyncStates => Set<EnergyMixSyncState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasPostgresExtension("btree_gist");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}

