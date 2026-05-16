using MTLParking.Backend.Database;
using System.Collections.Immutable;

namespace MTLParking.Backend.Business;

public interface ISpotBoundsDistributionService
{
    Dictionary<DistrictBounds, ImmutableList<ParkingSpot>> Distribute(IEnumerable<DistrictBounds> bounds, IEnumerable<ParkingSpot> spots);
}

public class SpotBoundsDistributionService : ISpotBoundsDistributionService
{
    public Dictionary<DistrictBounds, ImmutableList<ParkingSpot>> Distribute(IEnumerable<DistrictBounds> districtBounds, IEnumerable<ParkingSpot> spots)
    {
        var bounds = districtBounds.Select(b => KeyValuePair.Create(b, new MapBounds(southWest: b.SouthWest.FromCoordinatesToPoint(), northEast: b.NorthEast.FromCoordinatesToPoint())));

        var result = new Dictionary<DistrictBounds, ImmutableList<ParkingSpot>>();

        foreach (var spot in spots)
        {
            var validBounds = bounds.Where(b => spot.IndexingCoordinates.Any(c => b.Value.Contains(c.FromCoordinatesToPoint()))).Select(b => b.Key);

            foreach (var b in validBounds)
            {
                if (!result.ContainsKey(b))
                {
                    result[b] = ImmutableList<ParkingSpot>.Empty;
                }

                result[b] = result[b].Add(spot);
            }
        }

        return result;
    }
}