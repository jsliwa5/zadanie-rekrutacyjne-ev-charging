using EvCharging.Modules.EnergyMix.Entities;

namespace EvCharging.Modules.EnergyMix.Sync;

public interface ICarbonIntensityClient
{
    Task<IReadOnlyList<GenerationMixSlot>> GetGenerationMixAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default);
}

