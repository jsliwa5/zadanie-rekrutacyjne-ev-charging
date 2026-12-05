namespace EvCharging.Modules.Reservations;

public static class GeoDistance
{
    private const double EarthRadiusKm = 6371.0;

    /// <summary>
    /// Computes great-circle distance between two WGS84 coordinates in kilometers using the Haversine formula.
    /// </summary>
    public static double CalculateHaversineKm(double lat1, double lng1, double lat2, double lng2)
    {
        var dLat = DegreesToRadians(lat2 - lat1);
        var dLng = DegreesToRadians(lng2 - lng1);

        var radLat1 = DegreesToRadians(lat1);
        var radLat2 = DegreesToRadians(lat2);

        var sinHalfLat = Math.Sin(dLat / 2.0);
        var sinHalfLng = Math.Sin(dLng / 2.0);

        var a = sinHalfLat * sinHalfLat +
                Math.Cos(radLat1) * Math.Cos(radLat2) * sinHalfLng * sinHalfLng;

        var c = 2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(Math.Max(0.0, 1.0 - a)));
        return EarthRadiusKm * c;
    }

    private static double DegreesToRadians(double degrees) => degrees * (Math.PI / 180.0);
}

