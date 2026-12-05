using EvCharging.Modules.Reservations.Entities;
using FluentValidation;

namespace EvCharging.Modules.Reservations.Features.Reservations.CreateReservation;

public sealed class CreateReservationRequestValidator : AbstractValidator<CreateReservationRequest>
{
    public CreateReservationRequestValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.ChargerId)
            .NotEmpty();

        RuleFor(x => x.StartUtc)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(startUtc => startUtc.ToUniversalTime() >= timeProvider.GetUtcNow())
            .WithMessage("Reservation start time cannot be in the past.")
            .Must(startUtc => startUtc.ToUniversalTime() <= timeProvider.GetUtcNow().AddDays(Reservation.MaxAdvanceDays))
            .WithMessage($"Reservation start time cannot be more than {Reservation.MaxAdvanceDays} days in advance.")
            .Must(Reservation.IsAlignedToSlot)
            .WithMessage($"Reservation start time must be aligned to {Reservation.SlotAlignmentMinutes}-minute intervals (:00 or :30).");

        RuleFor(x => x.DurationHours)
            .InclusiveBetween(Reservation.MinDurationHours, Reservation.MaxDurationHours)
            .WithMessage($"DurationHours must be between {Reservation.MinDurationHours} and {Reservation.MaxDurationHours} full hours.");
    }
}

