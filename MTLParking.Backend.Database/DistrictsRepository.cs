using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using Microsoft.Extensions.Logging;

namespace MTLParking.Backend.Database;

public interface IDistrictsRepository
{
    public Task CreateOrUpdate(CancellationToken ct, DistrictBoundsModel bounds);

    public Task<DistrictBoundsModel?> Get(CancellationToken ct, string district, string city = "Montreal");

    public Task<IEnumerable<DistrictResponse>> GetNearest(CancellationToken ct, MapBounds bounds, string city = "Montreal");

    public Task<IEnumerable<DistrictBoundsModel>> GetAll(CancellationToken ct, string city = "Montreal");
}

public record DistrictResponse(string Name, int Version);

internal class CosmosDbDistrictsRepository : IDistrictsRepository
{
    private readonly Container _container;

    private readonly ILogger _logger;

    public CosmosDbDistrictsRepository(CosmosClient client, ILogger<CosmosDbDistrictsRepository> logger)
    {
        _logger = logger;
        _container = client.GetContainer("{database account name}", "{database name}");
    }

    public async Task CreateOrUpdate(CancellationToken ct, DistrictBoundsModel bounds)
    {
        var response = await _container.UpsertItemAsync(item: bounds, partitionKey: new PartitionKey(bounds.City), cancellationToken: ct);

        _logger.LogTrace("Request RU cost {cost} for adding district bounds.", response.RequestCharge);

        _logger.LogInformation("Bounds generated for {district}", bounds.Id);
    }

    public async Task<DistrictBoundsModel?> Get(CancellationToken ct, string district, string city = "Montreal")
    {
        var queryRequestOptions = new QueryRequestOptions
        {
            PartitionKey = new PartitionKey(city), // Ensures single-partition query
        };

        var query = _container.GetItemLinqQueryable<DistrictBoundsModel>()
            .Where(d => d.Id == district)
            .Where(d => d.City == city)
            .ToFeedIterator();

        if (!query.HasMoreResults)
        {
            return default;
        }

        var response = await query.ReadNextAsync(cancellationToken: ct);
        var result = response.FirstOrDefault();

        if (_logger.IsEnabled(LogLevel.Trace))
        {
            var diagnostics = response.Diagnostics;
            _logger.LogTrace("Response count {count}", response.Count);
            _logger.LogTrace("Query execution time {time}", diagnostics.GetClientElapsedTime());
            _logger.LogTrace("District RU/s {data}", response.RequestCharge);
            _logger.LogTrace("District request diagnostics {diagnostics}", diagnostics.ToString());
        }

        return result;
    }

    public async Task<IEnumerable<DistrictResponse>> GetNearest(CancellationToken ct, MapBounds bounds, string city = "Montreal")
    {
        var queryRequestOptions = new QueryRequestOptions
        {
            PartitionKey = new PartitionKey(city), // Ensures single-partition query
            MaxItemCount = 100,
        };

        var polygoneBounds = bounds.Bounds;
        var query = _container.GetItemLinqQueryable<DistrictBoundsModel>(requestOptions: queryRequestOptions)
            .Where(d => d.City == city)
            .Where(d => d.Bounds.Intersects(polygoneBounds))
            .ToFeedIterator();

        var results = await LoadItems(query, ct);

        return results.Select(x => new DistrictResponse(x.Id, x.Version));
    }

    public async Task<IEnumerable<DistrictBoundsModel>> GetAll(CancellationToken ct, string city = "Montreal")
    {
        var queryRequestOptions = new QueryRequestOptions
        {
            PartitionKey = new PartitionKey(city), // Ensures single-partition query
        };

        var query = _container.GetItemLinqQueryable<DistrictBoundsModel>()
            .Where(d => d.City == city)
            .ToFeedIterator();

        var detectedDistricts = new List<DistrictBoundsModel>();

        return await LoadItems(query, ct);
    }

    private async Task<IEnumerable<DistrictBoundsModel>> LoadItems(FeedIterator<DistrictBoundsModel> query, CancellationToken ct)
    {
        var detectedDistricts = new List<DistrictBoundsModel>();
        while (query.HasMoreResults)
        {
            var response = await query.ReadNextAsync(ct);
            detectedDistricts.AddRange(response);

            if (_logger.IsEnabled(LogLevel.Trace))
            {
                var diagnostics = response.Diagnostics;
                _logger.LogInformation("Response count {count}", response.Count);
                _logger.LogInformation("Query execution time {time}", diagnostics.GetClientElapsedTime());
                _logger.LogInformation("District RU/s {data}", response.RequestCharge);
                _logger.LogInformation("District request diagnostics {diagnostics}", diagnostics.ToString());
            }
        }

        return detectedDistricts;
    }
}