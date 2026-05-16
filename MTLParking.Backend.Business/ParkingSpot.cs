using Microsoft.Azure.Cosmos.Spatial;
using MTLParking.Backend.ExternalApis;
using MTLParking.Backend.Database;

namespace MTLParking.Backend.Business;

public record ParkingSpot
{
    public ParkingSpot(string identifier, IEnumerable<ParkingSignWithRule> signs, IEnumerable<Coordinates> indexingCoordinates, IEnumerable<Coordinates> simplifiedCoordinates, string streetName, IEnumerable<string> mergedStreets, bool isUndertermined)
    {
        Identifier = identifier;
        Signs = signs;
        IndexingCoordinates = indexingCoordinates;
        SimplifiedCoordinates = simplifiedCoordinates;
        StreetName = streetName;
        MergedStreets = mergedStreets;
        IsUndertermined = isUndertermined;
    }

    public ParkingSpotModel ToModel(string district, int version)
    {
        return new ParkingSpotModel()
        {
            Identifier = Identifier,
            District = district,
            Posts = Signs.GroupBy(x => x.PostIdentifier, (identifier, posts) =>
            {
                var coordinates = posts.First().Coordinates;
                return ParkingPostModel.FromPost(identifier, posts.Select(x => x.ToModel()), new Point(longitude: coordinates.Longitude, latitude: coordinates.Latitude));
            }),
            Version = version,
            LastUpdated = DateTimeOffset.UtcNow,
            StreetName = StreetName,
            MergedStreets = MergedStreets,
            IsUndertermined = IsUndertermined,
            Line = new LineString(
                IndexingCoordinates.Select(x => new Position([x.Longitude, x.Latitude])).ToList()
            ),
            SimplifiedCoordinates = SimplifiedCoordinates.Select(x => new ParkingSpotCoordinates() { Latitude = x.Latitude, Longitude = x.Longitude }),
        };
    }

    public string Identifier { get; init; }

    public IEnumerable<string> MergedStreets { get; init; }

    public IEnumerable<ParkingSignWithRule> Signs { get; init; }

    public IEnumerable<Coordinates> IndexingCoordinates { get; init; }

    public IEnumerable<Coordinates> SimplifiedCoordinates { get; init; }

    public string StreetName { get; init; }

    public bool IsUndertermined { get; init; }
}
