using EvCharging.Modules.EnergyMix.Contracts;
using EvCharging.Modules.EnergyMix.Exceptions;

namespace EvCharging.Modules.EnergyMix.Features.GetOptimalWindow;

public sealed class GetOptimalWindowHandler(IEnergyMixQueryService energyMixQueryService)
{
    public async Task<OptimalWindowResponse> HandleAsync(
        int durationHours,
        CancellationToken cancellationToken = default)
    {
        var candidateResult = await energyMixQueryService.GetCandidateWindowsAsync(durationHours, cancellationToken);

        var bestWindow = candidateResult.Windows.MaxBy(w => w.AverageCleanEnergyPercent)
            ?? throw new OptimalWindowNotFoundException(durationHours);

        return new OptimalWindowResponse(
            bestWindow.StartUtc,
            bestWindow.EndUtc,
            durationHours,
            Math.Round(bestWindow.AverageCleanEnergyPercent, 2, MidpointRounding.AwayFromZero),
            candidateResult.IsStale,
            candidateResult.LastSyncedAtUtc);
    }
}
