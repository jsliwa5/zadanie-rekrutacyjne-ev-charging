using System.Net.Http.Headers;
using EvCharging.Modules.EnergyMix.Contracts;
using EvCharging.Modules.EnergyMix.Features.GetForecast;
using EvCharging.Modules.EnergyMix.Features.GetOptimalWindow;
using EvCharging.Modules.EnergyMix.Persistence;
using EvCharging.Modules.EnergyMix.Sync;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

namespace EvCharging.Modules.EnergyMix;

public static class EnergyMixModule
{
    public static IServiceCollection AddEnergyMixModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<CarbonIntensityOptions>(configuration.GetSection(CarbonIntensityOptions.SectionName));

        services.AddHttpClient<ICarbonIntensityClient, CarbonIntensityClient>((serviceProvider, client) =>
            {
                var options = serviceProvider.GetRequiredService<IOptions<CarbonIntensityOptions>>().Value;
                client.BaseAddress = new Uri(options.BaseUrl);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            })
            .AddStandardResilienceHandler(options =>
            {
                options.Retry.MaxRetryAttempts = 2;
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(5);
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(15);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(12);
            });

        services.AddSingleton<EnergyMixSyncLock>();
        services.AddScoped<IEnergyMixRepository, EfEnergyMixRepository>();
        services.AddScoped<IEnergyMixSyncService, EnergyMixSyncService>();
        services.AddScoped<IEnergyMixQueryService, EnergyMixQueryService>();
        services.AddScoped<GetForecastHandler>();
        services.AddScoped<GetOptimalWindowHandler>();

        return services;
    }

    public static IEndpointRouteBuilder MapEnergyMixEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/energy-mix")
            .WithTags("Energy Mix");

        group.MapGetForecastEndpoint();
        group.MapGetOptimalWindowEndpoint();

        return endpoints;
    }
}

