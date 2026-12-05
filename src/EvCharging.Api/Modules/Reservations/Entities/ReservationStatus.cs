using System.Text.Json.Serialization;

namespace EvCharging.Modules.Reservations.Entities;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ReservationStatus
{
    Active = 1,
    Cancelled = 2
}

