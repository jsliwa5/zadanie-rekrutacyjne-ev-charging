using EvCharging.Shared.Exceptions;

namespace EvCharging.Modules.Reservations.Exceptions;

public sealed class ChargerNotFoundException(Guid chargerId)
    : NotFoundException($"Charger '{chargerId}' was not found.", "charger_not_found");

