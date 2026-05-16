using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using MTLParking.Backend.Business;

namespace MTLParking.Backend.Functions;

public class UpdateStreetTimer
{
    private readonly ILogger _logger;
    private readonly IDistrictService _districtService;
    private readonly JsonSerializerOptions _jsonSerializerOptions;
    private readonly IAzureFactory _azureFactory;

    public UpdateStreetTimer(
        ILogger<UpdateStreetTimer> logger,
        IDistrictService districtService,
        IAzureFactory azureFactory)
    {
        _jsonSerializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.General);

        _logger = logger;
        _districtService = districtService;
        _azureFactory = azureFactory;
    }

#if DEBUG
    [Function("UpdateStreetTimer")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Anonymous, "get", "post")] HttpRequestData req) // Scheduled for 9:00 UTC => 4:00 Eastern time.
    {
        _logger.LogDebug("UpdateStreetTimer AZ function has been started manually for debugging purposes");

        await Run(filterQuery: req.Query["q"]);

        _logger.LogInformation("UpdateStreetTimer AZ function has been executed manually succesfully.");

        return new OkResult();
    }
#else
    [Function("UpdateStreetTimer")]
    public async Task Run([TimerTrigger("0 0 9 */1 * *")] TimerInfo myTimer, CancellationToken ct) // Scheduled for 9:00 UTC => 4:00 Eastern time.
    {
        try
        {
            _logger.LogDebug("UpdateStreetTimer AZ function has been started: {startedTime}", DateTimeOffset.UtcNow);

            await Run(ct);

            if (myTimer.ScheduleStatus is not null)
            {
                _logger.LogTrace("Next timer schedule at: {nextDateTime}", myTimer.ScheduleStatus.Next);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Something went wrong while executing UpdateStreetTimer");

            throw;
        }
    }
#endif

    private async Task Run(CancellationToken? ct = null, string? filterQuery = null) // Scheduled for 9:00 UTC => 4:00 Eastern time.
    {
        var token = ct ?? CancellationToken.None;

        var districts = await _districtService.GenerateAll(token);

        // If there aren't any district generating, stop wasting resources and quit gracefully.
        if (!districts.Any())
        {
            _logger.LogInformation("No districts generated to be process. Exit gracefully.");
            return;
        }

        if (filterQuery is not null)
        {
            districts = districts.Where(x => x.Name.Contains(filterQuery));
        }

        // Get the queue associated
        var queueClient = _azureFactory.CreateQueueClient("district-processing-queue");
        await queueClient.CreateIfNotExistsAsync(cancellationToken: token);

        foreach (var district in districts)
        {
            _logger.LogTrace("Start preparing data for {district}", district);

            var message = JsonSerializer.Serialize(district, options: _jsonSerializerOptions);

            var b = Encoding.UTF8.GetBytes(message);

            var purifiedDistrictName = district.Name.Replace("-", string.Empty).RemoveDiacritics();
            var blobClient = _azureFactory.CreateBlobContainerClient("district-data-container");
            var blobName = purifiedDistrictName + ".json";
            var blob = blobClient.GetBlobClient(blobName);
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(message)))
            {
                await blob.UploadAsync(stream, overwrite: true, cancellationToken: token);
            }

            var encryptedName = Convert.ToBase64String(Encoding.UTF8.GetBytes(blobName));
            await queueClient.SendMessageAsync(encryptedName, cancellationToken: token);

            _logger.LogInformation("{district} has been queued to be processed", district.Name);
        }

        _logger.LogInformation("UpdateStreetTimer AZ function has been completed");
    }
}
