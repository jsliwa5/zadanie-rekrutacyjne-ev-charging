using System.Text.Json.Serialization;
using EvCharging.Modules.Reservations.Features.Chargers;

namespace EvCharging.Modules.Reservations.Features.Reservations.GetRecommendedSlot;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RecommendedSlotStatus
{
    Available,
    NoForecastWindows,
    NoAvailableSlots
}

public sealed record RecommendedSlotResponse(
    RecommendedSlotStatus Status,
    int DurationHours,
    RecommendedWindowDto? Recommendation,
    bool IsForecastStale,
    DateTimeOffset? ForecastLastSyncedAtUtc);

public sealed record RecommendedWindowDto(
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc,
    decimal AverageCleanEnergyPercent,
    ChargerResponse SuggestedCharger,
    IReadOnlyList<ChargerResponse> OtherAvailableChargers);

