using FluentValidation;

namespace EvCharging.Modules.Reservations.Features.Chargers.GetChargers;

public sealed class GetChargersQueryValidator : AbstractValidator<GetChargersQuery>
{
    public GetChargersQueryValidator()
    {
        this.AddGeoCoordinateRules();
    }
}

