using EvCharging.Shared.Exceptions;

namespace EvCharging.Modules.EnergyMix.Exceptions;

public sealed class OptimalWindowNotFoundException(int durationHours)
    : NotFoundException(
        $"No continuous {durationHours}-hour charging window is available in the current energy mix forecast.",
        "optimal_window_not_found");

