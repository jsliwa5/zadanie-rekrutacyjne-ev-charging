using EvCharging.Modules.EnergyMix.Entities;
using EvCharging.Modules.Reservations.Entities;
using Microsoft.EntityFrameworkCore;

namespace EvCharging.Shared.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<GenerationMixSlot> GenerationMixSlots => Set<GenerationMixSlot>();
    public DbSet<EnergyMixSyncState> EnergyMixSyncStates => Set<EnergyMixSyncState>();

    public DbSet<Charger> Chargers => Set<Charger>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasPostgresExtension("btree_gist");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}

