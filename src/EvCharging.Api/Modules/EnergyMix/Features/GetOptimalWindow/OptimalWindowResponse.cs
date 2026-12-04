namespace EvCharging.Modules.EnergyMix.Features.GetOptimalWindow;

public sealed record OptimalWindowResponse(
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc,
    int DurationHours,
    decimal AverageCleanEnergyPercent,
    bool IsStale,
    DateTimeOffset? LastSyncedAtUtc);

