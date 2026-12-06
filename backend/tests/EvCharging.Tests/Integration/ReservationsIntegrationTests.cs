using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EvCharging.Modules.Reservations.Entities;
using EvCharging.Modules.Reservations.Features.Reservations;
using EvCharging.Modules.Reservations.Features.Reservations.CreateReservation;

namespace EvCharging.Tests.Integration;

public sealed class ReservationsIntegrationTests(IntegrationTestFixture fixture)
    : IClassFixture<IntegrationTestFixture>, IAsyncLifetime
{
    private static readonly Guid WhitehallChargerId = Guid.Parse("20000000-0000-0000-0000-000000000001");

    public Task InitializeAsync() => fixture.ResetReservationsAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task ReservationLifecycle_CreateOverlapCancelAndRebook_WorksEndToEndInPostgreSql()
    {
        var startUtc = IntegrationTestFixture.FixedNowUtc.AddHours(4);
        var createRequest = new CreateReservationRequest(WhitehallChargerId, startUtc, DurationHours: 2);

        // 1. Create reservation on seeded charger
        var createResponse = await fixture.Client.PostAsJsonAsync("/api/reservations", createRequest);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<ReservationResponse>();
        Assert.NotNull(created);
        Assert.Equal(ReservationStatus.Active, created.Status);
        Assert.Equal(WhitehallChargerId, created.ChargerId);

        // 2. Overlapping booking on same charger -> 409 Conflict
        var overlapResponse = await fixture.Client.PostAsJsonAsync(
            "/api/reservations",
            new CreateReservationRequest(WhitehallChargerId, startUtc.AddHours(1), DurationHours: 2));
        Assert.Equal(HttpStatusCode.Conflict, overlapResponse.StatusCode);

        using (var overlapDoc = JsonDocument.Parse(await overlapResponse.Content.ReadAsStringAsync()))
        {
            Assert.Equal("reservation_overlap", overlapDoc.RootElement.GetProperty("errorCode").GetString());
        }

        // 3. Soft-cancel via DELETE -> 200 OK with Cancelled status
        var cancelResponse = await fixture.Client.DeleteAsync($"/api/reservations/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);

        var cancelled = await cancelResponse.Content.ReadFromJsonAsync<ReservationResponse>();
        Assert.NotNull(cancelled);
        Assert.Equal(ReservationStatus.Cancelled, cancelled.Status);
        Assert.NotNull(cancelled.CancelledAtUtc);

        // 4. Rebooking the exact same freed slot succeeds after cancellation
        var rebookResponse = await fixture.Client.PostAsJsonAsync("/api/reservations", createRequest);
        Assert.Equal(HttpStatusCode.Created, rebookResponse.StatusCode);
    }

    [Fact]
    public async Task ConcurrentReservations_ForSameChargerAndSlot_AllowsOnlyOneAndReturnsConflictForOthers()
    {
        var startUtc = IntegrationTestFixture.FixedNowUtc.AddHours(6);
        var request = new CreateReservationRequest(WhitehallChargerId, startUtc, DurationHours: 2);

        // Fire 5 concurrent HTTP requests for the exact same charger and slot
        var concurrentTasks = Enumerable.Range(0, 5)
            .Select(_ => fixture.Client.PostAsJsonAsync("/api/reservations", request))
            .ToArray();

        var responses = await Task.WhenAll(concurrentTasks);

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        foreach (var conflict in responses.Where(r => r.StatusCode == HttpStatusCode.Conflict))
        {
            using var doc = JsonDocument.Parse(await conflict.Content.ReadAsStringAsync());
            Assert.Equal("reservation_overlap", doc.RootElement.GetProperty("errorCode").GetString());
        }

        // Confirm only 1 active reservation was persisted in PostgreSQL
        var persisted = await fixture.Client.GetFromJsonAsync<List<ReservationResponse>>("/api/reservations?status=Active");
        Assert.NotNull(persisted);
        Assert.Single(persisted);
    }

    [Fact]
    public async Task CreateReservation_WithInvalidPayload_ReturnsUnifiedValidationProblemDetails()
    {
        var tooFarStart = IntegrationTestFixture.FixedNowUtc.AddDays(Reservation.MaxAdvanceDays + 1);
        var invalidRequest = new CreateReservationRequest(WhitehallChargerId, tooFarStart, DurationHours: 7);

        var response = await fixture.Client.PostAsJsonAsync("/api/reservations", invalidRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;

        Assert.Equal("about:blank", root.GetProperty("type").GetString());
        Assert.Equal("validation_failed", root.GetProperty("errorCode").GetString());
        Assert.True(root.GetProperty("errors").TryGetProperty("StartUtc", out _));
        Assert.True(root.GetProperty("errors").TryGetProperty("DurationHours", out _));
    }
}
