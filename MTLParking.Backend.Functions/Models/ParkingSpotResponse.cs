using MTLParking.Backend.Database;

namespace MTLParking.Backend.Functions;

public class ParkingSpotResponse
{
    public static ParkingSpotResponse FromModel(ParkingSpotModel model)
    {
        var coordinates = model.SimplifiedCoordinates.Any() ? model.SimplifiedCoordinates.Select(CoordinateModel.FromSimplifiedModel) : model.Line.Positions.Select(CoordinateModel.FromPosition);

        return new ParkingSpotResponse()
        {
            Identifier = model.Identifier,
            Posts = model.Posts.Select(ParkingPostResponse.FromModel),
            Coordinates = coordinates,
            LastUpdated = model.LastUpdated,
            StreetName = model.StreetName,
            IsUndertermined = model.IsUndertermined,
        };
    }

    required public string Identifier { get; init; }

    required public IEnumerable<ParkingPostResponse> Posts { get; init; }

    required public IEnumerable<CoordinateModel> Coordinates { get; init; }

    required public DateTimeOffset LastUpdated { get; init; }

    required public string StreetName { get; init; }

    required public bool IsUndertermined { get; init; }
}
