namespace EvCharging.Modules.EnergyMix.Entities;

public sealed class GenerationMixSlot
{
    public DateTimeOffset FromUtc { get; private set; }
    public DateTimeOffset ToUtc { get; private set; }

    public decimal Biomass { get; private set; }
    public decimal Coal { get; private set; }
    public decimal Imports { get; private set; }
    public decimal Gas { get; private set; }
    public decimal Nuclear { get; private set; }
    public decimal Other { get; private set; }
    public decimal Hydro { get; private set; }
    public decimal Solar { get; private set; }
    public decimal Wind { get; private set; }

    /// <summary>
    /// Total share of clean energy sources: biomass + nuclear + hydro + wind + solar.
    /// </summary>
    public decimal CleanEnergyPercent { get; private set; }

    public DateTimeOffset SyncedAtUtc { get; private set; }

    private GenerationMixSlot() { } // EF Core

    public static GenerationMixSlot Create(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        decimal biomass,
        decimal coal,
        decimal imports,
        decimal gas,
        decimal nuclear,
        decimal other,
        decimal hydro,
        decimal solar,
        decimal wind,
        DateTimeOffset syncedAtUtc = default)
    {
        var cleanEnergyPercent = Math.Round(
            biomass + nuclear + hydro + wind + solar,
            2,
            MidpointRounding.AwayFromZero);

        return new GenerationMixSlot
        {
            FromUtc = fromUtc.ToUniversalTime(),
            ToUtc = toUtc.ToUniversalTime(),
            Biomass = biomass,
            Coal = coal,
            Imports = imports,
            Gas = gas,
            Nuclear = nuclear,
            Other = other,
            Hydro = hydro,
            Solar = solar,
            Wind = wind,
            CleanEnergyPercent = cleanEnergyPercent,
            SyncedAtUtc = syncedAtUtc == default ? default : syncedAtUtc.ToUniversalTime()
        };
    }
}
