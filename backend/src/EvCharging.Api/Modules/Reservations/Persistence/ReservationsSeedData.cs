using EvCharging.Modules.Reservations.Entities;
using EvCharging.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EvCharging.Modules.Reservations.Persistence;

public static class ReservationsSeedData
{
    public static IReadOnlyList<Charger> CreateDefaultChargers() =>
    [
        Charger.Create(
            Guid.Parse("20000000-0000-0000-0000-000000000001"),
            "Westminster Whitehall Hub",
            "Westminster",
            "45 Whitehall, London SW1A 2BX",
            latitude: 51.5045,
            longitude: -0.1260),
        Charger.Create(
            Guid.Parse("20000000-0000-0000-0000-000000000002"),
            "Camden Lock Eco Charge",
            "Camden",
            "54 Chalk Farm Rd, London NW1 8AN",
            latitude: 51.5413,
            longitude: -0.1462),
        Charger.Create(
            Guid.Parse("20000000-0000-0000-0000-000000000003"),
            "Canary Wharf Jubilee Rapid",
            "Canary Wharf",
            "1 Canada Square, London E14 5AB",
            latitude: 51.5054,
            longitude: -0.0235),
        Charger.Create(
            Guid.Parse("20000000-0000-0000-0000-000000000004"),
            "Shoreditch High Street Point",
            "Shoreditch",
            "120 Shoreditch High St, London E1 6JN",
            latitude: 51.5246,
            longitude: -0.0780),
        Charger.Create(
            Guid.Parse("20000000-0000-0000-0000-000000000005"),
            "South Kensington Green Bay",
            "Kensington",
            "18 Exhibition Rd, London SW7 2DD",
            latitude: 51.4941,
            longitude: -0.1738),
        Charger.Create(
            Guid.Parse("20000000-0000-0000-0000-000000000006"),
            "Greenwich Peninsula SuperHub",
            "Greenwich",
            "Peninsula Square, London SE10 0DX",
            latitude: 51.5009,
            longitude: 0.0032)
    ];

    public static async Task SeedAsync(AppDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var existingChargerIds = await dbContext.Chargers
            .AsNoTracking()
            .Select(c => c.Id)
            .ToHashSetAsync(cancellationToken);

        var missingChargers = CreateDefaultChargers()
            .Where(c => !existingChargerIds.Contains(c.Id))
            .ToList();

        if (missingChargers.Count > 0)
        {
            dbContext.Chargers.AddRange(missingChargers);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
