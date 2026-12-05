namespace EvCharging.Modules.EnergyMix.Contracts;

public sealed record CandidateChargingWindow(
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc,
    decimal AverageCleanEnergyPercent);

