using EvCharging.Shared.Validation;

namespace EvCharging.Modules.EnergyMix.Features.GetOptimalWindow;

public static class GetOptimalWindowEndpoint
{
    public static RouteHandlerBuilder MapGetOptimalWindowEndpoint(this RouteGroupBuilder group) =>
        group.MapGet("/optimal-window", async (
                [AsParameters] GetOptimalWindowQuery query,
                GetOptimalWindowHandler handler,
                CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(query.DurationHours!.Value, cancellationToken)))
            .WithRequestValidation<GetOptimalWindowQuery>()
            .WithName("GetOptimalChargingWindow")
            .WithSummary("Find cleanest continuous charging window")
            .WithDescription("Finds the cleanest continuous charging window of 1 to 6 full hours across the next 48 hours of forecast data (may span midnight, skips time gaps).")
            .Produces<OptimalWindowResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
}
