using MTLParking.Backend.Database;

namespace MTLParking.Backend.Functions;

public class ParkingPostResponse
{
    public static ParkingPostResponse FromModel(ParkingPostModel model)
    {
        return new ParkingPostResponse()
        {
            Identifier = model.Identifier,
            Coordinates = CoordinateModel.FromPoint(model.Coordinates),
            Signs = model.Signs.Select(ParkingSignResponse.FromModel),
        };
    }

    required public int Identifier { get; init; }

    required public CoordinateModel Coordinates { get; init; }

    required public IEnumerable<ParkingSignResponse> Signs { get; init; }
}
