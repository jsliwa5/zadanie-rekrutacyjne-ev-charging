using FluentValidation;

namespace EvCharging.Modules.EnergyMix.Features.GetOptimalWindow;

public sealed class GetOptimalWindowQueryValidator : AbstractValidator<GetOptimalWindowQuery>
{
    public GetOptimalWindowQueryValidator()
    {
        RuleFor(x => x.DurationHours)
            .NotNull()
            .WithMessage("DurationHours is required.")
            .InclusiveBetween(SlidingWindowCalculator.MinDurationHours, SlidingWindowCalculator.MaxDurationHours)
            .WithMessage($"DurationHours must be between {SlidingWindowCalculator.MinDurationHours} and {SlidingWindowCalculator.MaxDurationHours} full hours.");
    }
}

