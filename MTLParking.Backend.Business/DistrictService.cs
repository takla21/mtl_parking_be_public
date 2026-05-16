using Microsoft.Extensions.Logging;
using MTLParking.Backend.ExternalApis;
using System.Collections.Immutable;

namespace MTLParking.Backend.Business;

public interface IDistrictService
{
    Task<IEnumerable<District>> GenerateAll(CancellationToken ct);
}

public class DistrictService : IDistrictService
{
    private readonly IStreetService _streetService;
    private readonly IParkingService _parkingService;
    private readonly ILogger _logger;

    private const string UnknownDistrictKey = "n/a";

    public DistrictService(IStreetService streetService, IParkingService parkingService, ILogger<DistrictService> logger)
    {
        _streetService = streetService;
        _parkingService = parkingService;
        _logger = logger;
    }

    public async Task<IEnumerable<District>> GenerateAll(CancellationToken ct)
    {
        _logger.LogDebug("Start generating all districts");

        // Get parkings
        var parkings = await _parkingService.Get(ct);

        // If there aren't any parkings, simply return no districts.
        if (!parkings.Any())
        {
            _logger.LogInformation("Parkings data is empty mostly because no parking data was updated.");

            return [];
        }

        // Load data
        var streetsTask = GetStreets(ct);
        var postsTask = SortPostsPerDistrict(ct, parkings);

        await Task.WhenAll(streetsTask, postsTask);

        var allStreets = await streetsTask;
        var allPosts = await postsTask;

        var unknownPosts = allPosts[UnknownDistrictKey];

        return allStreets
            .Where(x => !x.Key.Equals(UnknownDistrictKey, StringComparison.OrdinalIgnoreCase))
            .Select(s =>
            {
                var hasFoundAssociatedPosts = allPosts.TryGetValue(s.Key, out var posts);
                if (!hasFoundAssociatedPosts)
                {
                    posts = unknownPosts;
                }

                return new District(
                    Name: s.Key,
                    Posts: posts!,
                    Streets: s.Value.Select(Street.FromData),
                    AreParkingPostsUnprecise: hasFoundAssociatedPosts
                );
            }
       );
    }

    private async Task<Dictionary<string, ImmutableList<StreetData>>> GetStreets(CancellationToken ct)
    {
        _logger.LogDebug("Start loading streets data...");

        var streets = await _streetService.Get(ct);

        _logger.LogTrace("Start ordering streets per district.");

        // Group streets from district.
        var streetsPerDistrict = new Dictionary<string, ImmutableList<StreetData>>();

        foreach (var street in streets)
        {
            ct.ThrowIfCancellationRequested();

            var addLeft = street.LeftDistrict != null;
            var addRight = street.RightDistrict != null;

            if (addLeft)
            {
                if (!streetsPerDistrict.TryGetValue(street.LeftDistrict!, out _))
                {
                    streetsPerDistrict[street.LeftDistrict!] = ImmutableList<StreetData>.Empty;
                }

                streetsPerDistrict[street.LeftDistrict!] = streetsPerDistrict[street.LeftDistrict!].Add(street);
            }

            if (addRight && (street.RightDistrict!.Equals(street.LeftDistrict ?? string.Empty, StringComparison.OrdinalIgnoreCase)))
            {
                if (!streetsPerDistrict.TryGetValue(street.RightDistrict!, out _))
                {
                    streetsPerDistrict[street.RightDistrict!] = ImmutableList<StreetData>.Empty;
                }

                streetsPerDistrict[street.RightDistrict!] = streetsPerDistrict[street.RightDistrict!].Add(street);
            }

            if (!addLeft && !addRight)
            {
                if (!streetsPerDistrict.TryGetValue(UnknownDistrictKey, out _))
                {
                    streetsPerDistrict[UnknownDistrictKey] = ImmutableList<StreetData>.Empty;
                }

                streetsPerDistrict[UnknownDistrictKey] = streetsPerDistrict[UnknownDistrictKey].Add(street);
            }
        }

        _logger.LogInformation("Streets have been grouped by district.");

        return streetsPerDistrict;
    }

    private Task<Dictionary<string, IEnumerable<ParkingPost>>> SortPostsPerDistrict(CancellationToken ct, IEnumerable<ParkingSignData> signs)
    {
        return Task.Run(() =>
        {
            _logger.LogDebug("Start grouping parkings by its associated post.");

            // Group parkings from posts.
            var posts = signs
                .Where(x => x.IsVisible)
                .GroupBy(
                    p => p.PostIdentifier,
                    p => p,
                    (key, signsData) =>
                    {
                        IEnumerable<ParkingSign> resultSigns;
                        var firstSign = signsData.First();

                        var additionalSigns = signsData.Where(p => p.isPanonceau);
                        var normalSigns = signsData.Where(p => !p.isPanonceau);

                        // Check if there are any additional signs.
                        if (additionalSigns.Any())
                        {
                            resultSigns = normalSigns.Select(s => ParkingSign.fromData(data: s, additional: additionalSigns.FirstOrDefault(x => x.ArrowIdPost == s.ArrowIdPost || x.ArrowIdPost == 0)));
                        }
                        else
                        {
                            // If there are only normal signs, just iterate through them.
                            resultSigns = normalSigns.Select(s => ParkingSign.fromData(data: s));
                        }

                        return new ParkingPost(identifier: key, signs: resultSigns, coordinates: firstSign.Coordinates, district: firstSign.District ?? UnknownDistrictKey);
                    });

            _logger.LogTrace("Start ordering posts per district.");

            // Group posts from district.
            var postsPerDistrict = posts
                .GroupBy(x => x.District, x => x, (key, value) => KeyValuePair.Create(key, value))
                .ToDictionary();

            _logger.LogInformation("Posts have been grouped by district.");

            return postsPerDistrict;
        }, cancellationToken: ct);
    }
}
