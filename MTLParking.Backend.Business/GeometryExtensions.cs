using Microsoft.Azure.Cosmos.Spatial;
using MTLParking.Backend.ExternalApis;

namespace MTLParking.Backend.Business;

public static class GeometryExtensions
{
    private const double A = 6378137.0; // Semi-major axis (m)
    private const double F = 1 / 298.257223563; // Flattening
    private const double E2 = 2 * F - F * F; // Eccentricity squared
    private const double MtlAltitude = 233; // Montreal altitude.

    public static Coordinates ConvertCartesianToLatLng(this Vector3 vector)
    {
        double lon = Math.Atan2(vector.Y, vector.X);
        double p = Math.Sqrt(vector.X * vector.X + vector.Y * vector.Y);
        double lat = Math.Atan2(vector.Z, p * (1 - E2));
        double N;
        double alt;

        for (int i = 0; i < 5; i++) // Iterative improvement
        {
            N = A / Math.Sqrt(1 - E2 * Math.Pow(Math.Sin(lat), 2));
            alt = p / Math.Cos(lat) - N;
            lat = Math.Atan2(vector.Z, p * (1 - E2 * (N / (N + alt))));
        }

        return new Coordinates(latitude: Math.Round(RadToDeg(lat), 6), longitude: Math.Round(RadToDeg(lon), 6));// Rounding the results to avoid losing accuracy.
    }

    public static Vector3 ConvertLatLngToCartesian(this Coordinates coordinates)
    {
        double latRad = DegToRad(coordinates.Latitude);
        double lonRad = DegToRad(coordinates.Longitude);

        double n = A / Math.Sqrt(1 - E2 * Math.Pow(Math.Sin(latRad), 2));

        double x = (n + MtlAltitude) * Math.Cos(latRad) * Math.Cos(lonRad);
        double y = (n + MtlAltitude) * Math.Cos(latRad) * Math.Sin(lonRad);
        double z = (n * (1 - E2) + MtlAltitude) * Math.Sin(latRad);

        return new Vector3(Math.Round(x, 2), Math.Round(y, 2), Math.Round(z, 2)); // Rounding the results to avoid losing accuracy.
    }

    private static double DegToRad(double deg) => deg * Math.PI / 180.0;
    private static double RadToDeg(double rad) => rad * 180.0 / Math.PI;

    public static Point FromCoordinatesToPoint(this Coordinates coordinates)
    {
        return new Point(longitude: coordinates.Longitude, latitude: coordinates.Latitude);
    }
}
