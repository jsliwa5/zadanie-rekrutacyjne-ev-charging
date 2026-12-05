using EvCharging.Shared.Validation;

namespace EvCharging.Modules.Reservations.Features.Reservations.GetReservations;

public static class GetReservationsEndpoint
{
    public static RouteHandlerBuilder MapGetReservationsEndpoint(this RouteGroupBuilder group) =>
        group.MapGet("/", async (
                [AsParameters] GetReservationsQuery query,
                GetReservationsHandler handler,
                CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(query, cancellationToken)))
            .WithRequestValidation<GetReservationsQuery>()
            .WithName("GetReservations")
            .WithSummary("List reservations with optional charger, status, and calendar date-range filters")
            .Produces<IReadOnlyList<ReservationResponse>>(StatusCodes.Status200OK);
}

