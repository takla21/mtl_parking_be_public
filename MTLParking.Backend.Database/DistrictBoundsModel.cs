using Newtonsoft.Json;
using Microsoft.Azure.Cosmos.Spatial;

namespace MTLParking.Backend.Database;

public record DistrictBoundsModel
{
    public DistrictBoundsModel(string name, int idCount, string city, Point southWest, Point northEast, int version, DateTimeOffset lastUpdated)
    {
        Name = name;
        IdCount = idCount;
        Id = idCount == 0 ? name : string.Format("{0}_{1}", name, idCount);
        City = city;
        SouthWest = southWest;
        NorthEast = northEast;
        Version = version;
        NextVersion = version + 1;
        LastUpdated = lastUpdated;
        Bounds = new Polygon(
            [
                new LinearRing([
                    new Position(longitude: SouthWest.Position.Longitude, latitude: SouthWest.Position.Latitude),
                    new Position(longitude: NorthEast.Position.Longitude, latitude: SouthWest.Position.Latitude),
                    new Position(longitude: NorthEast.Position.Longitude, latitude: NorthEast.Position.Latitude),
                    new Position(longitude: SouthWest.Position.Longitude, latitude: NorthEast.Position.Latitude),
                    new Position(longitude: SouthWest.Position.Longitude, latitude: SouthWest.Position.Latitude)
                ])
            ],
            new GeometryParams() { BoundingBox = new BoundingBox(min: SouthWest.Position, max: NorthEast.Position) }
        );
    }

    [JsonProperty("id")]
    public string Id { get; init; }

    public string Name { get; init; }

    public int IdCount { get; init; }

    public string City { get; init; }

    public Point SouthWest { get; init; }

    public Point NorthEast { get; init; }

    public Polygon Bounds { get; init; }

    public int Version { get; init; } = -1;

    public int NextVersion { get; init; } = 0;

    public DateTimeOffset LastUpdated { get; init; }
}