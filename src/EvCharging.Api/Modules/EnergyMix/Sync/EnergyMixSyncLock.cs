namespace EvCharging.Modules.EnergyMix.Sync;

public sealed class EnergyMixSyncLock : IDisposable
{
    public SemaphoreSlim Semaphore { get; } = new(1, 1);

    public void Dispose() => Semaphore.Dispose();
}

