using EvCharging.Shared.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Testcontainers.PostgreSql;

namespace EvCharging.Tests.Integration;

public sealed class IntegrationTestFixture : IAsyncLifetime
{
    public static readonly DateTimeOffset FixedNowUtc = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:19-alpine")
        .WithDatabase("ev_charging_tests")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public FakeTimeProvider TimeProvider { get; } = new(FixedNowUtc);
    public WebApplicationFactory<Program> Factory { get; private set; } = null!;
    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        // Apply EF Core migrations before starting the host,
        // so ReservationsSeederHostedService can seed default chargers immediately on startup.
        var dbOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        await using (var dbContext = new AppDbContext(dbOptions))
        {
            await dbContext.Database.MigrateAsync();
        }

        Factory = new ApiWebApplicationFactory(_postgres.GetConnectionString(), TimeProvider);
        Client = Factory.CreateClient();
    }

    public async Task ResetReservationsAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync("TRUNCATE TABLE reservations;");
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }
        await _postgres.DisposeAsync();
    }

    private sealed class ApiWebApplicationFactory(
        string connectionString,
        TimeProvider timeProvider) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton(timeProvider);
            });
        }
    }
}

