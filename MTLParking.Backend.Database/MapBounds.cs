using Microsoft.Azure.Cosmos.Spatial;

namespace MTLParking.Backend.Database;

public record MapBounds
{
    public MapBounds(Point southWest, Point northEast)
    {
        if (southWest.Position.Latitude > northEast.Position.Latitude)
        {
            throw new ArgumentException("The latitude of the southwest corner cannot be larger than the latitude of the northeast corner.");
        }

        SouthWest = southWest;
        NorthEast = northEast;
    }

    public Point SouthWest { get; init; }

    public Point NorthEast { get; init; }

    public Polygon Bounds => new Polygon(
        [
            SouthWest.Position,
            new Position(longitude: NorthEast.Position.Longitude, latitude: SouthWest.Position.Latitude),
            NorthEast.Position,
            new Position(longitude: SouthWest.Position.Longitude, latitude: NorthEast.Position.Latitude),
            SouthWest.Position,
        ]
    );

    public bool Intersects(MapBounds other)
    {
        return NorthEast.Position.Longitude >= other.SouthWest.Position.Longitude
            && other.NorthEast.Position.Longitude >= SouthWest.Position.Longitude
            && NorthEast.Position.Latitude >= other.SouthWest.Position.Latitude
            && other.NorthEast.Position.Latitude >= SouthWest.Position.Latitude;
    }

    public bool Contains(Point point)
    {
        return ContainsLatitude(point.Position.Latitude) && ContainsLongitude(point.Position.Longitude);
    }

    private bool ContainsLatitude(double lat)
    {
        return SouthWest.Position.Latitude <= lat && lat <= NorthEast.Position.Latitude;
    }

    private bool ContainsLongitude(double lng)
    {
        if (SouthWest.Position.Longitude <= NorthEast.Position.Longitude)
        {
            return SouthWest.Position.Longitude <= lng && lng <= NorthEast.Position.Longitude;
        }
        else
        {
            return SouthWest.Position.Longitude <= lng || lng <= NorthEast.Position.Longitude;
        }
    }
}
