using System.Text;
using System.Text.Json;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Queues.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using MTLParking.Backend.Business;
using MTLParking.Backend.Database;
using Polly.Registry;

namespace MTLParking.Backend.Functions;

public class DistrictDatabaseWrite
{
    private static readonly TimeSpan InternalTimeLimit = TimeSpan.FromMinutes(8);

    private const int MinimumDelayResend = 180;
    private const int MaximumDelayResend = 300;
    private const int ErrorDelayWait = 30;

    private readonly ILogger _logger;
    private readonly JsonSerializerOptions _jsonSerializerOptions;
    private readonly IParkingSpotRepository _parkingSpotRepository;
    private readonly IDistrictsRepository _districtsRepository;
    private readonly ResiliencePipelineProvider<string> _pipelineProvider;
    private readonly IAzureFactory _azureFactory;

    public DistrictDatabaseWrite(
        ILogger<DistrictDatabaseWrite> logger,
        IParkingSpotRepository parkingSpotRepository,
        IDistrictsRepository districtRepository,
        ResiliencePipelineProvider<string> pipelineProvider,
        IAzureFactory blobContainerFactory)
    {
        _logger = logger;
        _jsonSerializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.General);
        _parkingSpotRepository = parkingSpotRepository;
        _districtsRepository = districtRepository;
        _pipelineProvider = pipelineProvider;
        _azureFactory = blobContainerFactory;
    }

    [Function(nameof(DistrictDatabaseWrite))]
    public async Task RunAsync([QueueTrigger("{queue name}", Connection = "AzureWebJobsStorage")] QueueMessage message, CancellationToken externalToken)
    {
        var startTime = DateTimeOffset.UtcNow;

        // Creating a new token with a lower time lower, to ensure that we have enough time to rewrite the file with the missing spots.
        using var internalCts = new CancellationTokenSource(InternalTimeLimit);
        using var combinationCts = CancellationTokenSource.CreateLinkedTokenSource(externalToken, internalCts.Token);
        var token = combinationCts.Token;

        // Get file name and extract district.
        var fileName = message.MessageText;

        _logger.LogDebug("Database writing function has been instantiated for {fileName}", fileName);

        var district = fileName;

        string? actualDistrictName = null;
        List<ParkingSpot>? remainingSpots = null;
        DistrictBounds? districtBounds = null;
        BlobClient? blob = null;
        int retryCount = -1;

        var bloblContainerClient = _azureFactory.CreateBlobContainerClient("{container name}");

        try
        {
            // Load file associated to the given district.
            _logger.LogTrace("Load data associated to {fileName}.", fileName);

            blob = bloblContainerClient.GetBlobClient(fileName);

            var jsonData = await blob.DownloadContentAsync(cancellationToken: token);
            var data = await JsonSerializer.DeserializeAsync<DistrictToWriteData>(jsonData.Value.Content.ToStream(), options: _jsonSerializerOptions, cancellationToken: token);

            // If data is null, something's wrong. Stop the execution.
            if (data is null)
            {
                _logger.LogError("data return null for {district}", district);

                // Delete the blob.
                await blob.DeleteAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: token);

                return;
            }

            actualDistrictName = data.DistrictName;
            district = actualDistrictName + "_" + data.DistrictBounds.Identifier;
            districtBounds = data.DistrictBounds;
            retryCount = data.RetryCount;

            // Get the current state of the district if exists.
            int version = 0;
            var districtData = await _districtsRepository.Get(token, district);
            if (districtData is not null)
            {
                version = districtData.NextVersion;
            }

            if (!data.Spots.Any())
            {
                _logger.LogWarning("There were no parking spots for {district}", district);

                await _districtsRepository.CreateOrUpdate(token, data.DistrictBounds.ToModel(data.DistrictName, version));

                // Delete the blob.
                await blob.DeleteAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: token);

                _logger.LogInformation("{district} bounds has been updated in the database", district);

                return;
            }

            remainingSpots = data.Spots.ToList();

            _logger.LogInformation("{district} data are ready to be writen in the database.", district);

            var pipeline = _pipelineProvider.GetPipeline("CosmosDBTooManyRequestBulkAdd");
            var failedAttempt = 0;
            for (var i = 0; i < data.Spots.Count; i++)
            {
                var spot = data.Spots[i];
                token.ThrowIfCancellationRequested();

                // The cancellation token may not be triggered automatically with the consumption plan, therefore we should manully check the time remaining.
                var timeElapsed = DateTimeOffset.UtcNow - startTime;
                if (timeElapsed >= InternalTimeLimit)
                {
                    _logger.LogWarning("Manually triggering the cancellation token for {district}.", district);

                    internalCts.Cancel();
                    token.ThrowIfCancellationRequested();
                }

                var timeRemaining = InternalTimeLimit - timeElapsed;

                try
                {
                    var delayTask = Task.Delay(timeRemaining, token);
                    var pipelineTask = pipeline.ExecuteAsync(async ct => await _parkingSpotRepository.Add(ct, district, spot.ToModel(district, version)), cancellationToken: token);

                    var completed = await Task.WhenAny(pipelineTask.AsTask(), delayTask);

                    if (completed == delayTask)
                    {
                        _logger.LogWarning("Manually triggering the cancellation token for {district}.", district);

                        internalCts.Cancel();
                        token.ThrowIfCancellationRequested();
                    }

                    remainingSpots.Remove(spot);

                    // Reset to 0.
                    failedAttempt = 0;
                }
                catch (Exception e)
                {
                    // In case it's due to ct being triggered, then let's just rethrow it.
                    if (e is OperationCanceledException)
                    {
                        throw;
                    }

                    // The cancellation token may not be triggered automatically with the consumption plan, therefore we should manully check the time remaining.
                    if (DateTimeOffset.UtcNow - startTime >= InternalTimeLimit)
                    {
                        _logger.LogWarning("Manually triggering the cancellation token for {district}.", district);

                        internalCts.Cancel();
                        token.ThrowIfCancellationRequested();
                    }

                    // Ensure that it has been more than 3 consecutive times.
                    if (failedAttempt++ > 3)
                    {
                        _logger.LogError("It's been 3 times, we were not able to add {spotId} due to {errorMessage}", spot.Identifier, e.Message);
                        throw;
                    }

                    // Otherwise, let's wait a bit before retry
                    await Task.Delay(TimeSpan.FromSeconds(ErrorDelayWait), token);

                    // Decrement so we try again with the spot that failed.
                    i--;
                }
            }

            _logger.LogInformation("{district} parking spot has been updated in the database.", district);

            await _districtsRepository.CreateOrUpdate(token, data.DistrictBounds.ToModel(data.DistrictName, version));

            _logger.LogInformation("{district} bounds has been updated in the database after {attemptCound} attemps", district, data.RetryCount);

            // Delete the blob once it's confirmed the data has been written in the database.
            try
            {
                await blob.DeleteAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: externalToken);
            }
            catch (Exception)
            {
                // I'll rather swallow and keep the file rather than causing issues.
                _logger.LogWarning("File name {fileName} was not deleted", fileName);
            }
        }
        catch (Exception e)
        {
            _logger.LogWarning("Is the internal cancellation token cancelled for district {district} = {isCancelled}", district, internalCts.IsCancellationRequested);

            // In case of an cancellation, we'll swallow the exception and readd the item in the queue with a delay to give us a better chance to complete it.
            if (e is OperationCanceledException && !externalToken.IsCancellationRequested)
            {
                // Override the current file with the remaining spots potentially to increase chance to complete the whole thing.
                if (remainingSpots is not null && districtBounds is not null && blob is not null && actualDistrictName is not null)
                {
                    var output = new DistrictToWriteData(remainingSpots, districtBounds, actualDistrictName)
                    {
                        RetryCount = retryCount + 1
                    };

                    var newFileName = Guid.NewGuid().ToString().Substring(0, 15) + ".json";
                    var newBlob = bloblContainerClient.GetBlobClient(newFileName);
                    var outputMessage = JsonSerializer.Serialize(output, options: _jsonSerializerOptions);
                    using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(outputMessage)))
                    {
                        var result = await newBlob.UploadAsync(stream, cancellationToken: externalToken);
                        if (result.GetRawResponse().IsError)
                        {
                            _logger.LogError("Something went wrong while creating {fileName}", newFileName);
                        }
                    }
                    _logger.LogInformation("Content of {oldFileName} has been moved to {newFileName}", fileName, newFileName);

                    _logger.LogWarning("There are still parking spots for {district} to write in database. Remaining count = {count}", district, remainingSpots.Count);

                    var encryptedName = Convert.ToBase64String(Encoding.UTF8.GetBytes(newFileName));
                    var queueClient = _azureFactory.CreateQueueClient("{queue name}");

                    var timeoutTime = new Random().Next(MinimumDelayResend, MaximumDelayResend);

                    await queueClient.SendMessageAsync(encryptedName, visibilityTimeout: TimeSpan.FromSeconds(timeoutTime), cancellationToken: externalToken);

                    // Delete the blob once it's confirmed the data has been written in the database.
                    try
                    {
                        await blob.DeleteAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: externalToken);
                    }
                    catch (Exception)
                    {
                        // I'll rather swallow and keep the file rather than causing issues. 
                        _logger.LogWarning("File name {fileName} was not deleted", fileName);
                    }

                    return;
                }

            }

            _logger.LogError(e, "Something went wrong while writing {district} parking spots in database. Was the azure function token cancelled={externalTokenStatus}. Message = {message}", district, externalToken.IsCancellationRequested, e.Message);

            // In case of an actual error, let's propagate the error, it will still requeue. Maybe it's bad luck or if it's a constant error, it will end after the retries limit (5).
            throw;
        }
    }
}
