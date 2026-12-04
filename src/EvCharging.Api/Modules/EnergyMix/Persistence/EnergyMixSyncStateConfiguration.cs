using EvCharging.Modules.EnergyMix.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EvCharging.Modules.EnergyMix.Persistence;

public sealed class EnergyMixSyncStateConfiguration : IEntityTypeConfiguration<EnergyMixSyncState>
{
    public void Configure(EntityTypeBuilder<EnergyMixSyncState> builder)
    {
        builder.ToTable("energy_mix_sync_state");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.LastSuccessfulSyncUtc)
            .HasColumnName("last_successful_sync_utc");

        builder.Property(x => x.LastAttemptUtc)
            .HasColumnName("last_attempt_utc");

        builder.Property(x => x.LastError)
            .HasColumnName("last_error")
            .HasMaxLength(1000);
    }
}

