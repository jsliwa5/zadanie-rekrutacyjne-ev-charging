namespace EvCharging.Modules.Reservations.Features.Reservations.GetRecommendedSlot;

public sealed record GetRecommendedSlotQuery(
    int? DurationHours,
    double? UserLat,
    double? UserLng) : IHasGeoCoordinates;

