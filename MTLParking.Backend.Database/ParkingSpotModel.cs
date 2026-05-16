using Microsoft.Azure.Cosmos.Spatial;
using Newtonsoft.Json;

namespace MTLParking.Backend.Database;

public record ParkingSpotModel
{
    [JsonProperty("id")]
    required public string Identifier { get; init; }

    required public string District { get; init; }

    required public IEnumerable<ParkingPostModel> Posts { get; init; }

    required public LineString Line { get; init; }

    required public int Version { get; init; } = 0;

    required public DateTimeOffset LastUpdated { get; init; }

    required public string StreetName { get; init; }

    required public IEnumerable<string> MergedStreets { get; init; } = [];

    required public IEnumerable<ParkingSpotCoordinates> SimplifiedCoordinates { get; init; } = [];

    required public bool IsUndertermined { get; init; } = false;
}

public record ParkingSpotCoordinates
{
    required public double Longitude { get; init; }

    required public double Latitude { get; init; }
}
