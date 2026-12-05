using FluentValidation;

namespace EvCharging.Modules.Reservations;

public interface IHasGeoCoordinates
{
    double? UserLat { get; }
    double? UserLng { get; }
}

public static class GeoValidationExtensions
{
    public static void AddGeoCoordinateRules<T>(this AbstractValidator<T> validator)
        where T : IHasGeoCoordinates
    {
        validator.RuleFor(x => x.UserLat)
            .NotNull()
            .When(x => x.UserLng.HasValue)
            .WithMessage("UserLat is required when UserLng is provided.");

        validator.RuleFor(x => x.UserLat)
            .InclusiveBetween(-90.0, 90.0)
            .When(x => x.UserLat.HasValue);

        validator.RuleFor(x => x.UserLng)
            .NotNull()
            .When(x => x.UserLat.HasValue)
            .WithMessage("UserLng is required when UserLat is provided.");

        validator.RuleFor(x => x.UserLng)
            .InclusiveBetween(-180.0, 180.0)
            .When(x => x.UserLng.HasValue);
    }
}

