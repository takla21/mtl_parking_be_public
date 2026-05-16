using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Cosmos.Spatial;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using MTLParking.Backend.Database;
using RequestsSignature.MtlParking;

namespace MTLParking.Backend.Functions;

public class GetParkingSpots
{
    private readonly ILogger<GetParkingSpots> _logger;
    private readonly IDistrictsRepository _districtsRepository;
    private readonly IParkingSpotRepository _parkingSpotRepository;
    private readonly IRequestsSignatureValidationService _signatureValidationService;

    public GetParkingSpots(ILogger<GetParkingSpots> logger, IDistrictsRepository districtsRepository, IParkingSpotRepository streetZonesRepository, IRequestsSignatureValidationService signatureValidationService)
    {
        _logger = logger;
        _districtsRepository = districtsRepository;
        _parkingSpotRepository = streetZonesRepository;
        _signatureValidationService = signatureValidationService;
    }

    [Function("Spots")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Anonymous, "get")] HttpRequest req, CancellationToken ct)
    {
        var requestIdentifier = Guid.NewGuid().ToString();
        try
        {
            var startTime = DateTimeOffset.UtcNow;
            _logger.LogDebug("Start execution of GetStreetZones at {startTime}", startTime);

            // Ensure this httprequest is authorized. Mostly to avoid unnecessary database query costs.
            var hmacErrorResult = await _signatureValidationService.VerifyHmacSignature(req, requestIdentifier);
            if (hmacErrorResult != null)
            {
                if (hmacErrorResult.Value is ErrorResponseModel response)
                {
                    _logger.LogWarning(response.Message);
                }

                return hmacErrorResult;
            }

            var queryWatch = new Stopwatch();
            queryWatch.Start();

            // Get maps bounds of the current user.
            var userBounds = new MapBounds(
                southWest: new Point(latitude: double.Parse(req.Query["southwestlat"][0]!), longitude: double.Parse(req.Query["southwestlong"][0]!)),
                northEast: new Point(latitude: double.Parse(req.Query["northeastlat"][0]!), longitude: double.Parse(req.Query["northeastlong"][0]!))
            );

            queryWatch.Stop();
            _logger.LogInformation("Extracting queries took {elapsed}", queryWatch.Elapsed);

            var districtWatch = new Stopwatch();
            districtWatch.Start();

            // Find all districts inside the user bounds.
            var detectedDistritcs = await _districtsRepository.GetNearest(ct, userBounds);

            _logger.LogInformation("Completed searching for all districts visible to the user given the user map bounds.");

            // In case the user is currently outside of the city of montreal, let's not waste any more time and return 404.
            if (!detectedDistritcs.Any())
            {
                var message = "No districts were detected. The user is probably outside of the city of montreal";
                _logger.LogWarning(message);

                return ErrorResponseModel.Create(HttpStatusCode.BadRequest, message, requestId: requestIdentifier, isOutsideOfCoverage: true);
            }

            districtWatch.Stop();
            _logger.LogInformation("Fetch all districts took {elapsed}", districtWatch.Elapsed);

            var zonesWatch = new Stopwatch();
            zonesWatch.Start();

            if (_logger.IsEnabled(LogLevel.Trace))
            {
                foreach (var district in detectedDistritcs)
                {
                    _logger.LogTrace("{district} was detected from the user's bound.", district);
                }
            }

            // Fetch all zones that are inside the user bounds based on the districts found.
            var zones = await Task.WhenAll(detectedDistritcs.Select(d => _parkingSpotRepository.Get(userBounds, d.Name, d.Version)));

            zonesWatch.Stop();
            _logger.LogInformation("Fetch all zones took {elapsed}", zonesWatch.Elapsed);

            var endTime = DateTimeOffset.UtcNow;
            _logger.LogInformation("Successfully found all street zones. It took {totalTime}", endTime - startTime);

            return new OkObjectResult(zones.SelectMany(x => x).Select(ParkingSpotResponse.FromModel).DistinctBy(x => x.Identifier));
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Request {identifier} failed...", requestIdentifier);
            return ErrorResponseModel.Create(HttpStatusCode.InternalServerError, string.Format("Something went wrong while fetching streets. Request Id = {0} for more details.", requestIdentifier), requestId: requestIdentifier);
        }
    }
}

