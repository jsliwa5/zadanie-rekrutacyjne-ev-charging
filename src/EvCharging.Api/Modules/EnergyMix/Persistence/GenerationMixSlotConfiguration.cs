using EvCharging.Modules.EnergyMix.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EvCharging.Modules.EnergyMix.Persistence;

public sealed class GenerationMixSlotConfiguration : IEntityTypeConfiguration<GenerationMixSlot>
{
    public void Configure(EntityTypeBuilder<GenerationMixSlot> builder)
    {
        builder.ToTable("generation_mix_slots");

        builder.HasKey(x => x.FromUtc);

        builder.Property(x => x.FromUtc)
            .HasColumnName("from_utc")
            .IsRequired();

        builder.Property(x => x.ToUtc)
            .HasColumnName("to_utc")
            .IsRequired();

        builder.Property(x => x.Biomass).HasColumnName("biomass").HasPrecision(5, 2);
        builder.Property(x => x.Coal).HasColumnName("coal").HasPrecision(5, 2);
        builder.Property(x => x.Imports).HasColumnName("imports").HasPrecision(5, 2);
        builder.Property(x => x.Gas).HasColumnName("gas").HasPrecision(5, 2);
        builder.Property(x => x.Nuclear).HasColumnName("nuclear").HasPrecision(5, 2);
        builder.Property(x => x.Other).HasColumnName("other").HasPrecision(5, 2);
        builder.Property(x => x.Hydro).HasColumnName("hydro").HasPrecision(5, 2);
        builder.Property(x => x.Solar).HasColumnName("solar").HasPrecision(5, 2);
        builder.Property(x => x.Wind).HasColumnName("wind").HasPrecision(5, 2);
        builder.Property(x => x.CleanEnergyPercent).HasColumnName("clean_energy_percent").HasPrecision(5, 2);

        builder.Property(x => x.SyncedAtUtc)
            .HasColumnName("synced_at_utc")
            .IsRequired();
    }
}

