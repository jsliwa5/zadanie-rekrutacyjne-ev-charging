using EvCharging.Modules.Reservations.Entities;
using FluentValidation;

namespace EvCharging.Modules.Reservations.Features.Reservations.GetRecommendedSlot;

public sealed class GetRecommendedSlotQueryValidator : AbstractValidator<GetRecommendedSlotQuery>
{
    public GetRecommendedSlotQueryValidator()
    {
        RuleFor(x => x.DurationHours)
            .NotNull()
            .WithMessage("DurationHours is required.")
            .InclusiveBetween(Reservation.MinDurationHours, Reservation.MaxDurationHours)
            .WithMessage($"DurationHours must be between {Reservation.MinDurationHours} and {Reservation.MaxDurationHours} full hours.");

        this.AddGeoCoordinateRules();
    }
}

