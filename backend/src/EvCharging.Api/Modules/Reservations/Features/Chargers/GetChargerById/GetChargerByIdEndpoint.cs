namespace EvCharging.Modules.Reservations.Features.Chargers.GetChargerById;

public static class GetChargerByIdEndpoint
{
    public static RouteHandlerBuilder MapGetChargerByIdEndpoint(this RouteGroupBuilder group) =>
        group.MapGet("/{id:guid}", async (
                Guid id,
                GetChargerByIdHandler handler,
                CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(id, cancellationToken)))
            .WithName("GetChargerById")
            .WithSummary("Get charger details by id")
            .Produces<ChargerResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);
}

