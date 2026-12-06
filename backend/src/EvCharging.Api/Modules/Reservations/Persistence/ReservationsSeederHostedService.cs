using EvCharging.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EvCharging.Modules.Reservations.Persistence;

public sealed class ReservationsSeederHostedService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<ReservationsSeederHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
        {
            logger.LogInformation("Applying pending EF Core database migrations...");
            await dbContext.Database.MigrateAsync(cancellationToken);
        }

        await ReservationsSeedData.SeedAsync(dbContext, cancellationToken);
        logger.LogInformation("Verified default EV chargers seed data.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
