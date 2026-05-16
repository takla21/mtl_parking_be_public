using Microsoft.Azure.Cosmos.Spatial;
using MTLParking.Backend.Database;

namespace MTLParking.Backend.Functions;

public record CoordinateModel
{
    public static CoordinateModel FromPoint(Point point)
    {
        return FromPosition(point.Position);
    }

    public static CoordinateModel FromPosition(Position position)
    {
        return new CoordinateModel()
        {
            Latitude = position.Latitude,
            Longitude = position.Longitude,
        };
    }

    public static CoordinateModel FromSimplifiedModel(ParkingSpotCoordinates position)
    {
        return new CoordinateModel()
        {
            Latitude = position.Latitude,
            Longitude = position.Longitude,
        };
    }

    public required double Latitude { get; init; }

    public required double Longitude { get; init; }
}
