namespace EvCharging.Modules.EnergyMix.Entities;

public sealed class EnergyMixSyncState
{
    public const int SingletonId = 1;

    public int Id { get; init; } = SingletonId;
    public DateTimeOffset? LastSuccessfulSyncUtc { get; init; }
    public DateTimeOffset? LastAttemptUtc { get; init; }
    public string? LastError { get; init; }
}
