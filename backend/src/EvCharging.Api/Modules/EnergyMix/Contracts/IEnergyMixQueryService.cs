namespace EvCharging.Modules.EnergyMix.Contracts;

public interface IEnergyMixQueryService
{
    /// <summary>
    /// Returns all continuous candidate charging windows for the requested duration (1..6 full hours)
    /// in chronological order (unsorted by score) in O(W) time.
    /// </summary>
    Task<CandidateWindowsResult> GetCandidateWindowsAsync(int durationHours, CancellationToken cancellationToken = default);
}

