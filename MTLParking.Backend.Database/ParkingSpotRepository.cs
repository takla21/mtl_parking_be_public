using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using Microsoft.Extensions.Logging;

namespace MTLParking.Backend.Database;

public interface IParkingSpotRepository
{
    public Task Add(CancellationToken ct, string district, ParkingSpotModel zone);

    public Task DeleteOldSpots(CancellationToken ct, string district, int currentVersion);

    public Task<IEnumerable<ParkingSpotModel>> Get(MapBounds bounds, string district, int version);
}

internal class CosmosDbParkingSpotRepository : IParkingSpotRepository
{
    private readonly Container _container;

    private readonly ILogger _logger;

    public CosmosDbParkingSpotRepository(CosmosClient client, ILogger<CosmosDbParkingSpotRepository> logger)
    {
        _logger = logger;
        _container = client.GetContainer("{database account name}", "{database name}");
    }

    public async Task Add(CancellationToken ct, string district, ParkingSpotModel spot)
    {
        var response = await _container.UpsertItemAsync(cancellationToken: ct, item: spot, partitionKey: new PartitionKey(district));

        _logger.LogTrace("Request RU cost {cost} for adding a parking spot.", response.RequestCharge);
    }

    public async Task DeleteOldSpots(CancellationToken ct, string district, int currentVersion)
    {
        var partitionKey = new PartitionKey(district);
        var queryRequestOptions = new QueryRequestOptions
        {
            PartitionKey = partitionKey, // Ensures single-partition query
        };

        using FeedIterator<ParkingSpotModel> iterator = _container.GetItemLinqQueryable<ParkingSpotModel>(requestOptions: queryRequestOptions)
            .Where(d => d.District == district)
            .Where(d => d.Version != currentVersion)
            .ToFeedIterator();

        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync();
            foreach (var item in response)
            {
                await _container.DeleteItemAsync<ParkingSpotModel>(item.Identifier, partitionKey);
            }
        }
    }

    public async Task<IEnumerable<ParkingSpotModel>> Get(MapBounds bounds, string district, int version)
    {
        var queryRequestOptions = new QueryRequestOptions
        {
            PartitionKey = new PartitionKey(district), // Ensures single-partition query
        };

        var polygoneBounds = bounds.Bounds;
        using FeedIterator<ParkingSpotModel> iterator = _container.GetItemLinqQueryable<ParkingSpotModel>(requestOptions: queryRequestOptions)
            .Where(d => d.District == district)
            .Where(d => d.Version == version)
            .Where(d => d.Line.Intersects(polygoneBounds))
            .ToFeedIterator();

        List<ParkingSpotModel> results = new List<ParkingSpotModel>();
        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync();
            foreach (var item in response)
            {
                results.Add(item);

                if (_logger.IsEnabled(LogLevel.Trace))
                {
                    var diagnostics = response.Diagnostics;
                    _logger.LogTrace("Response count {count}", response.Count);
                    _logger.LogTrace("Query execution time {time}", diagnostics.GetClientElapsedTime());
                    _logger.LogTrace("District RU/s {data}", response.RequestCharge);
                    _logger.LogTrace("District request diagnostics {diagnostics}", diagnostics.ToString());
                }
            }
        }

        return results;
    }
}