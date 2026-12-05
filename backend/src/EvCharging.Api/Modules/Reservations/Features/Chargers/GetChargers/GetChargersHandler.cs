using EvCharging.Modules.Reservations.Persistence;

namespace EvCharging.Modules.Reservations.Features.Chargers.GetChargers;

public sealed class GetChargersHandler(IChargerRepository repository)
{
    public async Task<IReadOnlyList<ChargerResponse>> HandleAsync(
        GetChargersQuery query,
        CancellationToken cancellationToken = default)
    {
        var chargers = await repository.GetAllAsync(cancellationToken);

        if (!query.UserLat.HasValue || !query.UserLng.HasValue)
        {
            return chargers.Select(c => ChargerResponse.FromEntity(c)).ToList();
        }

        return chargers
            .Select(c => (Charger: c, DistanceKm: GeoDistance.CalculateHaversineKm(
                query.UserLat.Value, query.UserLng.Value, c.Latitude, c.Longitude)))
            .OrderBy(x => x.DistanceKm)
            .ThenBy(x => x.Charger.Name)
            .Select(x => ChargerResponse.FromEntity(x.Charger, x.DistanceKm))
            .ToList();
    }
}

