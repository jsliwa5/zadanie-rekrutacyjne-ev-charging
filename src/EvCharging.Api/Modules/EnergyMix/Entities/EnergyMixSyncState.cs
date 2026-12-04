namespace EvCharging.Modules.EnergyMix.Entities;

public sealed class EnergyMixSyncState
{
    public const int SingletonId = 1;

    public int Id { get; private set; } = SingletonId;
    public DateTimeOffset? LastSuccessfulSyncUtc { get; private set; }
    public DateTimeOffset? LastAttemptUtc { get; private set; }
    public string? LastError { get; private set; }

    private EnergyMixSyncState() { } // EF Core

    public static EnergyMixSyncState Create(
        DateTimeOffset? lastSuccessfulSyncUtc,
        DateTimeOffset? lastAttemptUtc,
        string? lastError = null) =>
        new()
        {
            Id = SingletonId,
            LastSuccessfulSyncUtc = lastSuccessfulSyncUtc?.ToUniversalTime(),
            LastAttemptUtc = lastAttemptUtc?.ToUniversalTime(),
            LastError = lastError
        };
}

