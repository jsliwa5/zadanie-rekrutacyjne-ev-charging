namespace EvCharging.Modules.Reservations.Features.Reservations.GetReservationById;

public static class GetReservationByIdEndpoint
{
    public static RouteHandlerBuilder MapGetReservationByIdEndpoint(this RouteGroupBuilder group) =>
        group.MapGet("/{id:guid}", async (
                Guid id,
                GetReservationByIdHandler handler,
                CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(id, cancellationToken)))
            .WithName("GetReservationById")
            .WithSummary("Get reservation details by id")
            .Produces<ReservationResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);
}

