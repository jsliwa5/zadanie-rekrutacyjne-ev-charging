namespace EvCharging.Modules.EnergyMix.Sync;

public sealed class CarbonIntensityOptions
{
    public const string SectionName = "CarbonIntensity";

    public string BaseUrl { get; init; } = "https://api.carbonintensity.org.uk/";
    public int CacheTtlMinutes { get; init; } = 30;
    public int FailureCooldownMinutes { get; init; } = 2;
}
