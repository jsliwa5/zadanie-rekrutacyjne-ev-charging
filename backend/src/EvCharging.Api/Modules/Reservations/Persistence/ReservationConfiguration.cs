using EvCharging.Modules.Reservations.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EvCharging.Modules.Reservations.Persistence;

public sealed class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("reservations", table =>
        {
            table.HasCheckConstraint(
                "ck_reservations_duration_hours",
                $"duration_hours BETWEEN {Reservation.MinDurationHours} AND {Reservation.MaxDurationHours}");
            table.HasCheckConstraint(
                "ck_reservations_end_after_start",
                "end_utc > start_utc");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.ChargerId)
            .HasColumnName("charger_id")
            .IsRequired();

        builder.Property(x => x.StartUtc)
            .HasColumnName("start_utc")
            .IsRequired();

        builder.Property(x => x.EndUtc)
            .HasColumnName("end_utc")
            .IsRequired();

        builder.Property(x => x.DurationHours)
            .HasColumnName("duration_hours")
            .IsRequired();

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .IsRequired();

        builder.Property(x => x.CancelledAtUtc)
            .HasColumnName("cancelled_at_utc");

        builder.HasOne(x => x.Charger)
            .WithMany()
            .HasForeignKey(x => x.ChargerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.ChargerId, x.StartUtc, x.EndUtc })
            .HasDatabaseName("ix_reservations_active_charger_time")
            .HasFilter("status = 'Active'");
    }
}

