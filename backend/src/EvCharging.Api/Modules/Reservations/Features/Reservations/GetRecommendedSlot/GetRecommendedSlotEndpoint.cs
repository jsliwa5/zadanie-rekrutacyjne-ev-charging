using EvCharging.Shared.Validation;

namespace EvCharging.Modules.Reservations.Features.Reservations.GetRecommendedSlot;

public static class GetRecommendedSlotEndpoint
{
    public static RouteHandlerBuilder MapGetRecommendedSlotEndpoint(this RouteGroupBuilder group) =>
        group.MapGet("/recommended-slot", async (
                [AsParameters] GetRecommendedSlotQuery query,
                GetRecommendedSlotHandler handler,
                CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(query, cancellationToken)))
            .WithRequestValidation<GetRecommendedSlotQuery>()
            .WithName("GetRecommendedChargingSlot")
            .WithSummary("Find cleanest available charging window with optional geolocation tie-breaking")
            .WithDescription("Combines UK energy mix forecast windows with per-charger availability and Haversine distance tie-breaking.")
            .Produces<RecommendedSlotResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
}

