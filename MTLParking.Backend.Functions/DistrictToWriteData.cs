using MTLParking.Backend.Business;

namespace MTLParking.Backend.Functions;

public record DistrictToWriteData(List<ParkingSpot> Spots, DistrictBounds DistrictBounds, string DistrictName)
{
    public int RetryCount { get; init; } = 0;
}