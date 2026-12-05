using EvCharging.Shared.Validation;

namespace EvCharging.Modules.Reservations.Features.Reservations.CreateReservation;

public static class CreateReservationEndpoint
{
    public static RouteHandlerBuilder MapCreateReservationEndpoint(this RouteGroupBuilder group) =>
        group.MapPost("/", async (
                CreateReservationRequest request,
                CreateReservationHandler handler,
                CancellationToken cancellationToken) =>
            {
                var response = await handler.HandleAsync(request, cancellationToken);
                return TypedResults.Created($"/api/reservations/{response.Id}", response);
            })
            .WithRequestValidation<CreateReservationRequest>()
            .WithName("CreateReservation")
            .WithSummary("Create a charger reservation (1-6 full hours)")
            .Produces<ReservationResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
}

