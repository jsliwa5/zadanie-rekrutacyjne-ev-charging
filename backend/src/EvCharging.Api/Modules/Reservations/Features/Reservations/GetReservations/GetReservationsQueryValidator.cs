using FluentValidation;

namespace EvCharging.Modules.Reservations.Features.Reservations.GetReservations;

public sealed class GetReservationsQueryValidator : AbstractValidator<GetReservationsQuery>
{
    public GetReservationsQueryValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum()
            .When(x => x.Status.HasValue);

        RuleFor(x => x)
            .Must(x => x.FromUtc!.Value < x.ToUtc!.Value)
            .When(x => x.FromUtc.HasValue && x.ToUtc.HasValue)
            .WithMessage("FromUtc must be earlier than ToUtc.");
    }
}

