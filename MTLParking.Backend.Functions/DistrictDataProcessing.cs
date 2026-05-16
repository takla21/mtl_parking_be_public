using System.Text;
using System.Text.Json;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Queues.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using MTLParking.Backend.Business;

namespace MTLParking.Backend.Functions;

public class DistrictDataProcessing
{
    private readonly ILogger _logger;
    private readonly JsonSerializerOptions _jsonSerializerOptions;
    private readonly IStreetSegmentationService _streetService;
    private readonly IDistrictParkingPostBoundsService _boundsService;
    private readonly ISpotBoundsDistributionService _distributionService;
    private readonly IAzureFactory _azureFactory;

    public DistrictDataProcessing(
        ILogger<DistrictDataProcessing> logger,
        IStreetSegmentationService streetService,
        IDistrictParkingPostBoundsService boundsService,
        ISpotBoundsDistributionService distributionService,
        IAzureFactory azureFactory)
    {
        _jsonSerializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.General);
        _logger = logger;
        _streetService = streetService;
        _boundsService = boundsService;
        _distributionService = distributionService;
        _azureFactory = azureFactory;
    }

    [Function(nameof(DistrictDataProcessing))]
    public async Task Run([QueueTrigger("{queue name}", Connection = "AzureWebJobsStorage")] QueueMessage inputMessage)
    {
        // Get file name and extract district.
        var fileName = inputMessage.MessageText;
        var district = fileName.Split('.')[0];

        _logger.LogDebug("Processing function has been instantiated for {district}", district);

        try
        {
            // Load file associated to the given district.
            _logger.LogTrace("Load data associated to {district}.", district);

            var blobClient = _azureFactory.CreateBlobContainerClient("{container name}");
            var inputBlob = blobClient.GetBlobClient(inputMessage.MessageText);
            var jsonData = await inputBlob.DownloadContentAsync();
            var input = JsonSerializer.Deserialize<District>(jsonData.Value.Content.ToString(), options: _jsonSerializerOptions);

            _logger.LogInformation("Data for {district} is ready.", district);

            // Validate that data is not empty.
            if (input is null)
            {
                _logger.LogWarning("Data was empty for {district}", district);

                // Delete the blob 
                await inputBlob.DeleteAsync(DeleteSnapshotsOption.IncludeSnapshots);

                return;
            }

            // Reference actual name and not the one purified from previous task.
            district = input.Name;

            // Generate parking spots
            var spots = await GenerateSpots(district, input.Streets, input.Posts);

            _logger.LogTrace("Time to generate {district} bounds", district);

            // Generate district bounds.
            var bounds = DefineDistrictBounds(district, input.Streets);

            var queueClient = _azureFactory.CreateQueueClient("{queue name}");

            var spotsPerDistrict = _distributionService.Distribute(bounds, spots);

            var purifiedDistrictName = district.ToLower().Replace("-", string.Empty).Replace("\'", string.Empty).RemoveDiacritics();
            foreach (var finalDistrict in spotsPerDistrict)
            {
                // Ensure that file name is not longer than 20 characters.
                var districtNameFile = purifiedDistrictName + "-" + finalDistrict.Key.Identifier;
                if (districtNameFile.Length > 20)
                {
                    districtNameFile = districtNameFile[..17] + "-" + finalDistrict.Key.Identifier;
                }

                // Write a new blob content that will be written in the database.
                var outputFileName = districtNameFile + ".json";
                var outputBlob = blobClient.GetBlobClient(outputFileName);
                var output = new DistrictToWriteData(finalDistrict.Value.ToList(), finalDistrict.Key, district);
                var outputMessage = JsonSerializer.Serialize(output, options: _jsonSerializerOptions);
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(outputMessage)))
                {
                    var result = await outputBlob.UploadAsync(stream, overwrite: true);
                    if (result.GetRawResponse().IsError)
                    {
                        _logger.LogError("Something went wrong while overriding {fileName}", outputFileName);
                    }
                }

                _logger.LogInformation("{fileName} has been created successfully with initially {count} spots to add", outputFileName, output.Spots.Count);
                var encryptedFileName = Convert.ToBase64String(Encoding.UTF8.GetBytes(outputFileName));
                await queueClient.SendMessageAsync(encryptedFileName);
            }

            _logger.LogInformation("{district} has been processed successfully.", district);

            await inputBlob.DeleteAsync(DeleteSnapshotsOption.IncludeSnapshots);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Something went wrong while processing {district}. Error message = {errorMessage}", district, e.Message);

            throw;
        }
    }

    private IEnumerable<DistrictBounds> DefineDistrictBounds(
        string district,
        IEnumerable<Street> streets)
    {
        _logger.LogDebug("Start generating bounds for {district}", district);

        var bounds = _boundsService.FindBounds(streets);

        _logger.LogDebug("Bounds for {district} has been generated", district);

        return bounds;
    }

    private async Task<IEnumerable<ParkingSpot>> GenerateSpots(
        string district,
        IEnumerable<Street> streets,
        IEnumerable<ParkingPost> posts)
    {
        _logger.LogDebug("Start loading zones for {district}", district);

        // Process the district.
        var spots = await _streetService.GetSpotsFromDistrict(district, streets, posts);

        _logger.LogInformation("Zones generated for {district}", district);

        return spots;
    }
}
