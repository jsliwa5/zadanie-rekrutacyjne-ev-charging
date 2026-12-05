using EvCharging.Shared.Exceptions;

namespace EvCharging.Modules.EnergyMix.Exceptions;

public sealed class InvalidChargingDurationException(int durationHours)
    : BadRequestException(
        $"DurationHours must be between {SlidingWindowCalculator.MinDurationHours} and {SlidingWindowCalculator.MaxDurationHours} full hours (received: {durationHours}).",
        "invalid_charging_duration");

