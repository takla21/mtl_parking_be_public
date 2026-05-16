using MTLParking.Backend.ExternalApis;
using MTLParking.Backend.Database;

namespace MTLParking.Backend.Business;

public record DistrictBounds
{
    public DistrictBoundsModel ToModel(string district, int version, string city = "Montreal")
    {
        return new DistrictBoundsModel(
            name: district,
            idCount: Identifier,
            city: city,
            southWest: SouthWest.FromCoordinatesToPoint(),
            northEast: NorthEast.FromCoordinatesToPoint(),
            version: version,
            lastUpdated: DateTimeOffset.UtcNow);
    }

    required public int Identifier { get; init; }

    required public Coordinates NorthEast { get; init; }

    required public Coordinates SouthWest { get; init; }
}
