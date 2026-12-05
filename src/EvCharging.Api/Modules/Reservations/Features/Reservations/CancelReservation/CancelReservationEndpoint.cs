namespace EvCharging.Modules.Reservations.Features.Reservations.CancelReservation;

public static class CancelReservationEndpoint
{
    public static RouteHandlerBuilder MapCancelReservationEndpoint(this RouteGroupBuilder group) =>
        group.MapDelete("/{id:guid}", async (
                Guid id,
                CancelReservationHandler handler,
                CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(id, cancellationToken)))
            .WithName("CancelReservation")
            .WithSummary("Soft-cancel an upcoming active reservation")
            .Produces<ReservationResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
}

