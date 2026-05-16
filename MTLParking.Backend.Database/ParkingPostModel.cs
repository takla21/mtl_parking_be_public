using Microsoft.Azure.Cosmos.Spatial;
using Newtonsoft.Json;

namespace MTLParking.Backend.Database;

public record ParkingPostModel
{
    public static ParkingPostModel FromPost(int identifier, IEnumerable<ParkingSignModel> signs, Point Coordinates)
    {
        return new ParkingPostModel()
        {
            Identifier = identifier,
            Signs = signs,
            Coordinates = Coordinates,
        };
    }

    [JsonProperty("id")]
    required public int Identifier { get; init; }

    required public Point Coordinates { get; init; }

    required public IEnumerable<ParkingSignModel> Signs { get; init; }
}