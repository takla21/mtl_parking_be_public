using MTLParking.Backend.ExternalApis;

namespace MTLParking.Backend.Business;

public record ParkingPost
{
    public ParkingPost(int identifier, IEnumerable<ParkingSign> signs, Coordinates coordinates, string district)
    {
        Identifier = identifier;
        Signs = signs;
        Coordinates = coordinates;
        CartesianCoordiantes = coordinates.ConvertLatLngToCartesian();
        District = district;
    }

    public int Identifier { get; init; }

    public IEnumerable<ParkingSign> Signs { get; init; }

    public Coordinates Coordinates { get; init; }

    public Vector3 CartesianCoordiantes { get; init; }

    public string District { get; init; }
}
