namespace EvCharging.Modules.Reservations.Entities;

public sealed class Charger
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string District { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public double Latitude { get; private set; }
    public double Longitude { get; private set; }

    private Charger() { } // EF Core

    public static Charger Create(
        Guid id,
        string name,
        string district,
        string address,
        double latitude,
        double longitude) =>
        new()
        {
            Id = id,
            Name = name.Trim(),
            District = district.Trim(),
            Address = address.Trim(),
            Latitude = latitude,
            Longitude = longitude
        };
}
