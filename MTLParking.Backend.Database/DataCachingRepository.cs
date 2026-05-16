using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace MTLParking.Backend.Database;

public interface IDataCachingRepository
{
    public Task SetCurrent(CancellationToken ct, byte[] data);

    public Task<byte[]?> GetCurrent(CancellationToken ct);
}

internal class CosmosDbDataCachingRepository : IDataCachingRepository
{
    private readonly string _dataIdentifier = "mtl";

    private readonly Container _container;

    private readonly ILogger _logger;
    private readonly IVersionService _versionService;

    public CosmosDbDataCachingRepository(CosmosClient client, ILogger<CosmosDbDataCachingRepository> logger, IVersionService versionService)
    {
        _logger = logger;
        _versionService = versionService;
        _container = client.GetContainer("{database account name}", "{database name}");
    }

    public async Task SetCurrent(CancellationToken ct, byte[] data)
    {
        var model = new CachingModel()
        {
            Id = _dataIdentifier,
            Data = data,
            LastUpdated = DateTimeOffset.UtcNow,
            Version = _versionService.Current
        };

        var response = await _container.UpsertItemAsync(cancellationToken: ct, item: model, partitionKey: new PartitionKey(model.Id));

        _logger.LogTrace("Request RU cost {cost} for adding district bounds.", response.RequestCharge);
    }

    public async Task<byte[]?> GetCurrent(CancellationToken ct)
    {
        var query = _container.GetItemLinqQueryable<CachingModel>()
            .Where(d => d.Id == _dataIdentifier)
            .Select(x => x.Data)
            .ToFeedIterator();

        if (!query.HasMoreResults)
        {
            return default;
        }

        var response = await query.ReadNextAsync(ct);
        var result = response.FirstOrDefault();

        if (_logger.IsEnabled(LogLevel.Trace))
        {
            var diagnostics = response.Diagnostics;
            _logger.LogInformation("Response count {count}", response.Count);
            _logger.LogInformation("Query execution time {time}", diagnostics.GetClientElapsedTime());
            _logger.LogInformation("District RU/s {data}", response.RequestCharge);
            _logger.LogInformation("District request diagnostics {diagnostics}", diagnostics.ToString());
        }

        return result;
    }

    private record CachingModel
    {
        [JsonProperty("id")]
        required public string Id { get; init; }

        required public byte[] Data { get; init; }

        required public DateTimeOffset LastUpdated { get; init; }

        required public string Version { get; init; }
    }
}