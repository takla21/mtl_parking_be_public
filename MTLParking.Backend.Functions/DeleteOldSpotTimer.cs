using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using MTLParking.Backend.Database;
using System.Text;

namespace MTLParking.Backend.Functions;

public class DeleteOldSpotTimer
{
    private readonly ILogger _logger;
    private readonly IDistrictsRepository _districtsRepository;
    private readonly IAzureFactory _azureFactory;

    public DeleteOldSpotTimer(ILogger<DeleteOldSpotTimer> logger, IDistrictsRepository districtsRepository, IAzureFactory azureFactory)
    {
        _logger = logger;
        _districtsRepository = districtsRepository;
        _azureFactory = azureFactory;
    }

#if DEBUG
    [Function("deleteOldSpots")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Anonymous, "get", "post")] HttpRequestData req)
    {
        _logger.LogDebug("DeleteOldSpotTimer AZ function has been started manually for debugging purposes");

        await Run();

        _logger.LogInformation("DeleteOldSpotTimer AZ function has been executed manually succesfully.");

        return new OkResult();
    }
#else
    [Function("DeleteOldSpotTimer")]
    public async Task Run([TimerTrigger("0 11 12 */1 *")]  TimerInfo myTimer, CancellationToken ct) // Scheduled for 11:00 UTC on each 12th of the month => 6:00 Eastern time.
    {
        _logger.LogDebug("DeleteOldSpotTimer AZ function has been started: {startedTime}", DateTimeOffset.UtcNow);

        await Run(ct);

        if (myTimer.ScheduleStatus is not null)
        {
            _logger.LogTrace("Next timer schedule at: {nextDateTime}", myTimer.ScheduleStatus.Next);
        }
    }
#endif

    private async Task Run(CancellationToken? ct = null)
    {
        var token = ct ?? CancellationToken.None;

        var districts = await _districtsRepository.GetAll(token);

        var maxDelaySeconds = (int)Math.Floor((10 * 60 * 1000.0d) / districts.Count());
        var minDelaySeconds = (int)Math.Floor(maxDelaySeconds * 0.5);

        var random = new Random();

        foreach (var district in districts)
        {
            _logger.LogTrace("Start processing {district}", district.Id);

            if (district.Version >= 3)
            {
                _logger.LogInformation("{district} needs to be cleaned up", district.Id); 
                
                var encryptedName = Convert.ToBase64String(Encoding.UTF8.GetBytes(district.Id));
                var queueClient = _azureFactory.CreateQueueClient("{queue name}");

                await queueClient.SendMessageAsync(encryptedName, cancellationToken: token);

                // Wait a bit before continuing to give a head start and avoiding too many requests.
                await Task.Delay(random.Next(minDelaySeconds, maxDelaySeconds));

                _logger.LogInformation("{district} has been queued to be cleaned up", district.Id);
            }

            _logger.LogInformation("{district} has been processed", district.Id);
        }

        _logger.LogInformation("All districts has been processed successfully");
    }
}
