using EvCharging.Modules.Reservations.Features.Chargers.GetChargerById;
using EvCharging.Modules.Reservations.Features.Chargers.GetChargers;
using EvCharging.Modules.Reservations.Features.Reservations.CancelReservation;
using EvCharging.Modules.Reservations.Features.Reservations.CreateReservation;
using EvCharging.Modules.Reservations.Features.Reservations.GetRecommendedSlot;
using EvCharging.Modules.Reservations.Features.Reservations.GetReservationById;
using EvCharging.Modules.Reservations.Features.Reservations.GetReservations;
using EvCharging.Modules.Reservations.Persistence;

namespace EvCharging.Modules.Reservations;

public static class ReservationsModule
{
    public static IServiceCollection AddReservationsModule(this IServiceCollection services)
    {
        services.AddScoped<IChargerRepository, EfChargerRepository>();
        services.AddScoped<IReservationRepository, EfReservationRepository>();
        services.AddHostedService<ReservationsSeederHostedService>();

        services.AddScoped<GetChargersHandler>();
        services.AddScoped<GetChargerByIdHandler>();

        services.AddScoped<CreateReservationHandler>();
        services.AddScoped<CancelReservationHandler>();
        services.AddScoped<GetReservationsHandler>();
        services.AddScoped<GetReservationByIdHandler>();
        services.AddScoped<GetRecommendedSlotHandler>();

        return services;
    }

    public static IEndpointRouteBuilder MapReservationsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var chargersGroup = endpoints.MapGroup("/api/chargers")
            .WithTags("Chargers");
        chargersGroup.MapGetChargersEndpoint();
        chargersGroup.MapGetChargerByIdEndpoint();

        var reservationsGroup = endpoints.MapGroup("/api/reservations")
            .WithTags("Reservations");
        reservationsGroup.MapGetReservationsEndpoint();
        reservationsGroup.MapGetReservationByIdEndpoint();
        reservationsGroup.MapCreateReservationEndpoint();
        reservationsGroup.MapCancelReservationEndpoint();
        reservationsGroup.MapGetRecommendedSlotEndpoint();

        return endpoints;
    }
}
