using EvCharging.Modules.EnergyMix.Contracts;
using EvCharging.Modules.EnergyMix.Exceptions;

namespace EvCharging.Modules.EnergyMix.Features.GetOptimalWindow;

public sealed class GetOptimalWindowHandler(IEnergyMixQueryService energyMixQueryService)
{
    public async Task<OptimalWindowResponse> HandleAsync(
        GetOptimalWindowQuery query,
        CancellationToken cancellationToken = default)
    {
        var durationHours = query.DurationHours!.Value;
        var candidateResult = await energyMixQueryService.GetCandidateWindowsAsync(durationHours, cancellationToken);

        var bestWindow = candidateResult.Windows.MaxBy(w => w.AverageCleanEnergyPercent)
            ?? throw new OptimalWindowNotFoundException(durationHours);

        return new OptimalWindowResponse(
            bestWindow.StartUtc,
            bestWindow.EndUtc,
            durationHours,
            bestWindow.AverageCleanEnergyPercent,
            candidateResult.IsStale,
            candidateResult.LastSyncedAtUtc);
    }
}

