using MTLParking.Backend.ExternalApis;

namespace MTLParking.Backend.Business;

public interface IDistrictParkingPostBoundsService
{
    IEnumerable<DistrictBounds> FindBounds(IEnumerable<Street> streets);
}

public class DistrictParkingPostBoundsService : IDistrictParkingPostBoundsService
{
    private const int SingleBoundThreshold = 500;
    private const int TwoBoundsThreshold = 1000;
    private const int FourBoundsThreshold = 2000;

    public IEnumerable<DistrictBounds> FindBounds(IEnumerable<Street> streets)
    {
        double? southWestLong = null;
        double? southWestLat = null;
        double? northEastLong = null;
        double? northEastLat = null;

        var count = 0;

        foreach (var street in streets)
        {
            foreach (var side in new StreetSide?[] { street.Left, street.Right })
            {
                if (side is null)
                {
                    continue;
                }

                foreach (var current in side.Coordinates)
                {
                    if (southWestLong == null)
                    {
                        southWestLong = current.Longitude;
                        southWestLat = current.Latitude;
                        continue;
                    }

                    if (northEastLong == null)
                    {
                        var isLongSouth = current.Longitude < southWestLong;
                        northEastLong = isLongSouth ? southWestLong : current.Longitude;
                        southWestLong = isLongSouth ? current.Longitude : southWestLong;
                        var isLatSouth = current.Latitude < southWestLat;
                        northEastLat = isLatSouth ? southWestLat : current.Latitude;
                        southWestLat = isLatSouth ? current.Latitude : southWestLat;
                        continue;
                    }

                    if (current.Longitude < southWestLong)
                    {
                        southWestLong = current.Longitude;
                    }

                    if (current.Latitude < southWestLat)
                    {
                        southWestLat = current.Latitude;
                    }

                    if (current.Longitude > northEastLong)
                    {
                        northEastLong = current.Longitude;
                    }

                    if (current.Latitude > northEastLat)
                    {
                        northEastLat = current.Latitude;
                    }
                }
            }

            count++;
        }

        var southWest = new Coordinates(longitude: southWestLong!.Value, latitude: southWestLat!.Value);
        var northEast = new Coordinates(longitude: northEastLong!.Value, latitude: northEastLat!.Value);

        if (southWest.Longitude >= northEast.Longitude || southWest.Latitude >= northEast.Latitude)
        {
            throw new InvalidDataException("it's not properly ordered.");
        }

        // Return a signle bound when there are less than 500 streets.
        if (count < SingleBoundThreshold)
        {
            var results = new List<DistrictBounds>
            {
                new DistrictBounds()
                {
                    Identifier = 0, // Unique item, so setting to 0, so it's pretty when naming this bound.
                    SouthWest = southWest,
                    NorthEast = northEast,
                }
            };

            return results;
        }

        // Divide the whole district into 2 bounds when less than 1000 streets.
        if (count < TwoBoundsThreshold)
        {
            var results = new List<DistrictBounds>();
            var differenceHalfLong = (northEast!.Longitude - southWest!.Longitude) * 0.5;
            var differenceHalfLat = (northEast!.Latitude - southWest!.Latitude) * 0.5;
            results.Add(new DistrictBounds()
            {
                Identifier = 1,
                SouthWest = southWest,
                NorthEast = new Coordinates(longitude: southWest.Longitude + differenceHalfLong, latitude: northEast.Latitude),
            });
            results.Add(new DistrictBounds()
            {
                Identifier = 2,
                SouthWest = new Coordinates(longitude: southWest.Longitude + differenceHalfLong, latitude: southWest.Latitude),
                NorthEast = northEast,
            });

            return results;
        }

        // Divide the whole district into 4 bounds when less than 2000 streets.
        if (count < FourBoundsThreshold)
        {
            return GetDividedBounds(southWest: southWest, northEast: northEast, itemPerAxis: 2);
        }

        // Divide the whole district into 16 bounds when more than 2000 streets.
        return GetDividedBounds(southWest: southWest, northEast: northEast, itemPerAxis: 4);
    }

    private IEnumerable<DistrictBounds> GetDividedBounds(Coordinates southWest, Coordinates northEast, int itemPerAxis)
    {
        var results = new List<DistrictBounds>();
        var count = 1;

        var distanceLong = (northEast.Longitude - southWest.Longitude) / itemPerAxis;
        var distanceLat = (northEast.Latitude - southWest.Latitude) / itemPerAxis;

        for (var i = 0; i < itemPerAxis; i++)
        {
            var longStart = southWest.Longitude + (i * distanceLong);
            var longEnd = i == itemPerAxis - 1 ? northEast.Longitude : longStart + distanceLong;
            for (var j = 0; j < itemPerAxis; j++)
            {
                var latStart = southWest.Latitude + (j * distanceLat);
                var latEnd = j == itemPerAxis - 1 ? northEast.Latitude : latStart + distanceLat;

                results.Add(new DistrictBounds()
                {
                    Identifier = count++,
                    SouthWest = new Coordinates(longitude: longStart, latitude: latStart),
                    NorthEast = new Coordinates(longitude: longEnd, latitude: latEnd),
                });
            }
        }

        return results;
    }
}