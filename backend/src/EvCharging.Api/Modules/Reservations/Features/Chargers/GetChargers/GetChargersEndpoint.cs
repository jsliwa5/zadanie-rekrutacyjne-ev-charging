using EvCharging.Shared.Validation;

namespace EvCharging.Modules.Reservations.Features.Chargers.GetChargers;

public static class GetChargersEndpoint
{
    public static RouteHandlerBuilder MapGetChargersEndpoint(this RouteGroupBuilder group) =>
        group.MapGet("/", async (
                [AsParameters] GetChargersQuery query,
                GetChargersHandler handler,
                CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(query, cancellationToken)))
            .WithRequestValidation<GetChargersQuery>()
            .WithName("GetChargers")
            .WithSummary("List EV chargers with optional Haversine distance sorting")
            .Produces<IReadOnlyList<ChargerResponse>>(StatusCodes.Status200OK);
}

