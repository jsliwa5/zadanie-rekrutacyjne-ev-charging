namespace EvCharging.Modules.Reservations.Features.Chargers.GetChargers;

public sealed record GetChargersQuery(
    double? UserLat,
    double? UserLng) : IHasGeoCoordinates;

