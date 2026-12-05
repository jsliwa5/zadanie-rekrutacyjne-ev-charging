using EvCharging.Shared.Persistence;

namespace EvCharging.Modules.Reservations.Persistence;

public sealed class ReservationsSeederHostedService(
    IServiceScopeFactory scopeFactory,
    ILogger<ReservationsSeederHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await ReservationsSeedData.SeedAsync(dbContext, cancellationToken);
        logger.LogInformation("Verified default EV chargers seed data.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

