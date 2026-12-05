using EvCharging.Modules.Reservations.Exceptions;

namespace EvCharging.Modules.Reservations.Entities;

public sealed class Reservation
{
    public const int MinDurationHours = 1;
    public const int MaxDurationHours = 6;
    public const int MaxAdvanceDays = 14;
    public const int SlotAlignmentMinutes = 30;
    private const long SlotAlignmentTicks = SlotAlignmentMinutes * TimeSpan.TicksPerMinute;

    public Guid Id { get; private set; }
    public Guid ChargerId { get; private set; }

    public DateTimeOffset StartUtc { get; private set; }
    public DateTimeOffset EndUtc { get; private set; }
    public int DurationHours { get; private set; }

    public ReservationStatus Status { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? CancelledAtUtc { get; private set; }

    public Charger Charger { get; private set; } = null!;

    private Reservation() { } // EF Core

    public static bool IsAlignedToSlot(DateTimeOffset timestampUtc) =>
        timestampUtc.ToUniversalTime().Ticks % SlotAlignmentTicks == 0;

    public static Reservation Create(
        Guid chargerId,
        DateTimeOffset startUtc,
        int durationHours,
        DateTimeOffset nowUtc)
    {
        if (chargerId == Guid.Empty)
        {
            throw new InvalidReservationException("ChargerId is required.");
        }

        if (durationHours is < MinDurationHours or > MaxDurationHours)
        {
            throw new InvalidReservationException(
                $"Reservation duration must be between {MinDurationHours} and {MaxDurationHours} full hours.");
        }

        var normalizedStart = startUtc.ToUniversalTime();
        var normalizedNow = nowUtc.ToUniversalTime();

        if (normalizedStart < normalizedNow)
        {
            throw new InvalidReservationException("Reservation start time cannot be in the past.");
        }

        if (normalizedStart > normalizedNow.AddDays(MaxAdvanceDays))
        {
            throw new InvalidReservationException(
                $"Reservation start time cannot be more than {MaxAdvanceDays} days in advance.");
        }

        if (!IsAlignedToSlot(normalizedStart))
        {
            throw new InvalidReservationException(
                $"Reservation start time must be aligned to {SlotAlignmentMinutes}-minute intervals (:00 or :30).");
        }

        return new Reservation
        {
            Id = Guid.CreateVersion7(),
            ChargerId = chargerId,
            StartUtc = normalizedStart,
            EndUtc = normalizedStart.AddHours(durationHours),
            DurationHours = durationHours,
            Status = ReservationStatus.Active,
            CreatedAtUtc = normalizedNow
        };
    }

    public void Cancel(DateTimeOffset nowUtc)
    {
        if (Status == ReservationStatus.Cancelled)
        {
            throw new ReservationCancellationException($"Reservation '{Id}' is already cancelled.");
        }

        var normalizedNow = nowUtc.ToUniversalTime();
        if (StartUtc <= normalizedNow)
        {
            throw new ReservationCancellationException($"Reservation '{Id}' has already started and cannot be cancelled.");
        }

        Status = ReservationStatus.Cancelled;
        CancelledAtUtc = normalizedNow;
    }

    public bool OverlapsWith(DateTimeOffset otherStartUtc, DateTimeOffset otherEndUtc) =>
        StartUtc < otherEndUtc && EndUtc > otherStartUtc;
}

