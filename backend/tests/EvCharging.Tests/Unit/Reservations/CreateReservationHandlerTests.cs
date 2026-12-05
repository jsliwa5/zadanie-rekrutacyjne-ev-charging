using EvCharging.Modules.Reservations.Entities;
using EvCharging.Modules.Reservations.Exceptions;
using EvCharging.Modules.Reservations.Features.Reservations.CreateReservation;
using EvCharging.Modules.Reservations.Persistence;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace EvCharging.Tests.Unit.Reservations;

public sealed class CreateReservationHandlerTests
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private static readonly Charger TestCharger = Charger.Create(
        Guid.Parse("20000000-0000-0000-0000-000000000001"),
        "Westminster Whitehall Hub",
        "Westminster",
        "45 Whitehall, London SW1A 2BX",
        latitude: 51.5045,
        longitude: -0.1260);

    private readonly IChargerRepository _chargerRepository = Substitute.For<IChargerRepository>();
    private readonly IReservationRepository _reservationRepository = Substitute.For<IReservationRepository>();
    private readonly FakeTimeProvider _timeProvider = new(NowUtc);

    private CreateReservationHandler CreateSut() =>
        new(_chargerRepository, _reservationRepository, _timeProvider);

    [Fact]
    public async Task HandleAsync_WhenChargerExistsAndSlotIsFree_SavesAndReturnsReservation()
    {
        var startUtc = NowUtc.AddHours(2);
        var request = new CreateReservationRequest(TestCharger.Id, startUtc, DurationHours: 2);

        _chargerRepository.GetByIdAsync(TestCharger.Id, Arg.Any<CancellationToken>())
            .Returns(TestCharger);
        _reservationRepository.HasOverlappingActiveAsync(
                TestCharger.Id, startUtc, startUtc.AddHours(2), Arg.Any<CancellationToken>())
            .Returns(false);

        var response = await CreateSut().HandleAsync(request);

        Assert.Equal(TestCharger.Id, response.ChargerId);
        Assert.Equal(TestCharger.Name, response.ChargerName);
        Assert.Equal(startUtc, response.StartUtc);
        Assert.Equal(startUtc.AddHours(2), response.EndUtc);
        Assert.Equal(ReservationStatus.Active, response.Status);
        await _reservationRepository.Received(1).AddAsync(
            Arg.Is<Reservation>(r => r.ChargerId == TestCharger.Id && r.StartUtc == startUtc && r.DurationHours == 2),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_WhenSlotOverlapsActiveReservation_ThrowsOverlapExceptionAndDoesNotSave()
    {
        var startUtc = NowUtc.AddHours(2);
        var request = new CreateReservationRequest(TestCharger.Id, startUtc, DurationHours: 2);

        _chargerRepository.GetByIdAsync(TestCharger.Id, Arg.Any<CancellationToken>())
            .Returns(TestCharger);
        _reservationRepository.HasOverlappingActiveAsync(
                TestCharger.Id, startUtc, startUtc.AddHours(2), Arg.Any<CancellationToken>())
            .Returns(true);

        await Assert.ThrowsAsync<ReservationOverlapException>(() => CreateSut().HandleAsync(request));

        await _reservationRepository.DidNotReceive().AddAsync(
            Arg.Any<Reservation>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_WhenChargerDoesNotExist_ThrowsChargerNotFoundException()
    {
        var missingChargerId = Guid.NewGuid();
        var request = new CreateReservationRequest(missingChargerId, NowUtc.AddHours(2), DurationHours: 1);

        _chargerRepository.GetByIdAsync(missingChargerId, Arg.Any<CancellationToken>())
            .Returns((Charger?)null);

        await Assert.ThrowsAsync<ChargerNotFoundException>(() => CreateSut().HandleAsync(request));

        await _reservationRepository.DidNotReceive().AddAsync(
            Arg.Any<Reservation>(), Arg.Any<CancellationToken>());
    }
}

