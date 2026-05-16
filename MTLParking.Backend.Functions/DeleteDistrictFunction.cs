using Azure.Storage.Queues.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using MTLParking.Backend.Database;
using Polly.Registry;

namespace MTLParking.Backend.Functions;

public class DeleteDistrictFunction
{
    private readonly ILogger _logger;
    private readonly IDistrictsRepository _districtsRepository;
    private readonly IParkingSpotRepository _parkingSpotRepository;
    private readonly ResiliencePipelineProvider<string> _pipelineProvider;

    public DeleteDistrictFunction(ILogger<DeleteDistrictFunction> logger, IDistrictsRepository districtsRepository, IParkingSpotRepository parkingSpotRepository, ResiliencePipelineProvider<string> pipelineProvider)
    {
        _logger = logger;
        _districtsRepository = districtsRepository;
        _parkingSpotRepository = parkingSpotRepository;
        _pipelineProvider = pipelineProvider;
    }

    [Function(nameof(DeleteDistrictFunction))]
    public async Task Run([QueueTrigger("{queue name}", Connection = "AzureWebJobsStorage")] QueueMessage message, CancellationToken ct)
    {
        var districtName = message.MessageText;

        _logger.LogDebug("DeleteDistrictFunction called for {district}", districtName);

        var district = await _districtsRepository.Get(ct, districtName);

        _logger.LogTrace("Time to delete old items for {district}", districtName);

        var pipeline = _pipelineProvider.GetPipeline("CosmosDBTooManyRequestBulkAdd");

        await pipeline.ExecuteAsync(async ct2 => await _parkingSpotRepository.DeleteOldSpots(ct2, districtName, district!.Version), cancellationToken: ct);

        _logger.LogInformation("All old items for {district} were deleted", districtName);

        await _districtsRepository.CreateOrUpdate(ct, district! with { NextVersion = 0 });

        _logger.LogInformation("Next version for {district} has been set to 0.", districtName);
    }
}
