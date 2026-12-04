using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using EvCharging.Modules.EnergyMix.Entities;

namespace EvCharging.Modules.EnergyMix.Sync;

public sealed class CarbonIntensityClient(
    HttpClient httpClient,
    TimeProvider timeProvider) : ICarbonIntensityClient
{
    public async Task<IReadOnlyList<GenerationMixSlot>> GetGenerationMixAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default)
    {
        var fromFormatted = fromUtc.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm'Z'", CultureInfo.InvariantCulture);
        var toFormatted = toUtc.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm'Z'", CultureInfo.InvariantCulture);

        var response = await httpClient.GetFromJsonAsync<CarbonIntensityResponse>(
            $"generation/{fromFormatted}/{toFormatted}",
            cancellationToken);

        if (response?.Data is null || response.Data.Count == 0)
        {
            return [];
        }

        var syncedAtUtc = timeProvider.GetUtcNow().ToUniversalTime();
        var slots = new List<GenerationMixSlot>(response.Data.Count);

        foreach (var item in response.Data)
        {
            if (item.GenerationMix is null)
            {
                continue;
            }

            decimal biomass = 0m, coal = 0m, imports = 0m, gas = 0m, nuclear = 0m,
                    other = 0m, hydro = 0m, solar = 0m, wind = 0m;

            foreach (var entry in item.GenerationMix)
            {
                switch (entry.Fuel?.ToLowerInvariant())
                {
                    case "biomass": biomass = entry.Perc; break;
                    case "coal": coal = entry.Perc; break;
                    case "imports": imports = entry.Perc; break;
                    case "gas": gas = entry.Perc; break;
                    case "nuclear": nuclear = entry.Perc; break;
                    case "other": other = entry.Perc; break;
                    case "hydro": hydro = entry.Perc; break;
                    case "solar": solar = entry.Perc; break;
                    case "wind": wind = entry.Perc; break;
                }
            }

            slots.Add(GenerationMixSlot.Create(
                item.From,
                item.To,
                biomass,
                coal,
                imports,
                gas,
                nuclear,
                other,
                hydro,
                solar,
                wind,
                syncedAtUtc));
        }

        return slots;
    }

    private sealed record CarbonIntensityResponse(
        [property: JsonPropertyName("data")] List<GenerationSlotItem>? Data);

    private sealed record GenerationSlotItem(
        [property: JsonPropertyName("from")] DateTimeOffset From,
        [property: JsonPropertyName("to")] DateTimeOffset To,
        [property: JsonPropertyName("generationmix")] List<FuelMixItem>? GenerationMix);

    private sealed record FuelMixItem(
        [property: JsonPropertyName("fuel")] string? Fuel,
        [property: JsonPropertyName("perc")] decimal Perc);
}

