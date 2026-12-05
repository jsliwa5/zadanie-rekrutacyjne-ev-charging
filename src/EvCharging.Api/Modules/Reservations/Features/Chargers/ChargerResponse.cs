using EvCharging.Modules.Reservations.Entities;

namespace EvCharging.Modules.Reservations.Features.Chargers;

public sealed record ChargerResponse(
    Guid Id,
    string Name,
    string District,
    string Address,
    double Latitude,
    double Longitude,
    double? DistanceKm)
{
    public static ChargerResponse FromEntity(Charger charger, double? distanceKm = null) =>
        new(
            charger.Id,
            charger.Name,
            charger.District,
            charger.Address,
            charger.Latitude,
            charger.Longitude,
            distanceKm.HasValue ? Math.Round(distanceKm.Value, 2, MidpointRounding.AwayFromZero) : null);
}

