namespace EvCharging.Modules.EnergyMix.Features.GetForecast;

public static class GetForecastEndpoint
{
    public static RouteHandlerBuilder MapGetForecastEndpoint(this RouteGroupBuilder group) =>
        group.MapGet("/forecast", async (GetForecastHandler handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(cancellationToken)))
            .WithName("GetEnergyMixForecast")
            .WithSummary("Get 3-day UK energy mix forecast")
            .WithDescription("Returns daily average generation mix percentages, clean energy share, and slot completeness metadata for today, tomorrow, and the day after tomorrow.")
            .Produces<EnergyMixForecastResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
}

