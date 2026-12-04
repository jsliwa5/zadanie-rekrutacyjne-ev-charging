using EvCharging.Shared.Exceptions;

namespace EvCharging.Modules.EnergyMix.Exceptions;

public sealed class EnergyMixUnavailableException()
    : ServiceUnavailableException(
        "UK Carbon Intensity API is currently unavailable and no cached generation mix data exists.",
        "energy_mix_unavailable");

