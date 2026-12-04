namespace EvCharging.Modules.EnergyMix.Contracts;

public sealed record CandidateWindowsResult(
    IReadOnlyList<CandidateChargingWindow> Windows,
    bool IsStale,
    DateTimeOffset? LastSyncedAtUtc);

