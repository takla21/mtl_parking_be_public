using Microsoft.Extensions.Logging;

namespace MTLParking.Backend.Business;

public interface IStreetSegmentationService
{
    Task<IEnumerable<ParkingSpot>> GetSpotsFromDistrict(string district, IEnumerable<Street> streets, IEnumerable<ParkingPost> posts);
}

public class StreetSegmentationService : IStreetSegmentationService
{
    private readonly IParkingSpotFactory _parkingSpotFactory;
    private readonly ILogger _logger;

    public StreetSegmentationService(IParkingSpotFactory streetZoneFactory, ILogger<StreetSegmentationService> logger)
    {
        _parkingSpotFactory = streetZoneFactory;
        _logger = logger;
    }

    public async Task<IEnumerable<ParkingSpot>> GetSpotsFromDistrict(string district, IEnumerable<Street> streets, IEnumerable<ParkingPost> posts)
    {
        _logger.LogDebug("Starting processing streets on {district}", district);

        var streetWithExtrapolatedCoordinates = streets
            .Select(x =>
            {
                StreetCoordinatesInformation? left = null;
                StreetCoordinatesInformation? right = null;

                if (x.Left != null)
                {
                    left = new StreetCoordinatesInformation(x.Left!.Coordinates, 1, x.Left!.IsOnMedianStripSide);
                }

                if (x.Right != null)
                {
                    right = new StreetCoordinatesInformation(x.Right!.Coordinates, 1, x.Right!.IsOnMedianStripSide);
                }

                return new StreetDetails(x, left, right);
            });

        var tree = new StreetFinderTree(streetWithExtrapolatedCoordinates);

        _logger.LogTrace("Post has been triaged for {district}", district);

        var streetsResult = new Dictionary<StreetDetails, (Dictionary<int, List<ParkingPost>>, Dictionary<int, List<ParkingPost>>)>();

        foreach (var post in posts)
        {
            var nearest = tree.GetNearestStreet(post.CartesianCoordiantes);

            // Skip posts which are not associated with a street.
            if (nearest == null)
            {
                continue;
            }

            // Skip parking that are not nearby enough of a valid street.
            if (Math.Floor(nearest.Distance) > 7)
            {
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    var streetIdentifiers = string.Empty;

                    if (nearest.Street.MergedStreets.Any())
                    {
                        streetIdentifiers = string.Empty;
                        foreach (var streetId in nearest.Street.MergedStreets)
                        {
                            streetIdentifiers += streetId + "-";
                        }
                    }
                    else
                    {
                        streetIdentifiers = nearest.Street.Identifier;
                    }

                    _logger.LogDebug("Post {pId} was not nearby enough of a street. The nearest is {sId} with distance = {distance}m", post.Identifier, streetIdentifiers, nearest.Distance);
                }
                continue;
            }

            if (!streetsResult.TryGetValue(nearest.Street, out var sides))
            {
                streetsResult[nearest.Street] = ([], []);
            }

            var side = nearest.IsLeft ? streetsResult[nearest.Street].Item1 : streetsResult[nearest.Street].Item2;
            if (!side.TryGetValue(nearest.Index, out _))
            {
                side[nearest.Index] = new List<ParkingPost>();
            }
            side[nearest.Index].Add(post);
        }

        var results = await Task.WhenAll(streetsResult
            .Where(x => ProcessOnlPossibleStreets(x.Key))
            .Select(street => Task.Run(() => _parkingSpotFactory.Create(street.Key, street.Value.Item1, street.Value.Item2))));

        var undeterminateSpot = streetWithExtrapolatedCoordinates
            .Where(ProcessOnlPossibleStreets)
            .Except(streetsResult.Keys).Select(_parkingSpotFactory.CreateUndeterminateSpots);

        _logger.LogInformation("Streets on {district} have been processed successfully!", district);

        return results.Concat(undeterminateSpot).SelectMany(x => x);
    }

    private bool ProcessOnlPossibleStreets(StreetDetails details)
    {
        if (!details.IsParkingPossible)
        {
            return false;
        }

        var firstCoordinates = details.Coordinates.First().ConvertLatLngToCartesian();
        var lastCoordinates = details.Coordinates.Last().ConvertLatLngToCartesian();

        var dist = lastCoordinates.Substract(firstCoordinates).DistanceSquared();

        return dist > 15 * 15; // Process only parking spots that are at least 15m in length (5m edges + ~5m car length)
    }
}
