namespace EvCharging.Modules.EnergyMix.Features.GetForecast;

public sealed record EnergyMixForecastResponse(
    IReadOnlyList<DailyEnergyMixDto> Days,
    bool IsStale,
    DateTimeOffset? LastSyncedAtUtc);

public sealed record DailyEnergyMixDto(
    DateOnly Date,
    EnergyMixBreakdownDto? AverageMix,
    decimal? CleanEnergyPercent,
    int SlotsCount,
    int ExpectedSlotsCount,
    bool IsComplete);

public sealed record EnergyMixBreakdownDto(
    decimal Biomass,
    decimal Coal,
    decimal Imports,
    decimal Gas,
    decimal Nuclear,
    decimal Other,
    decimal Hydro,
    decimal Solar,
    decimal Wind);
