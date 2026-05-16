using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using Microsoft.Extensions.Logging;

namespace MTLParking.Backend.Database;

public interface IMobileVersionRepository
{
    Task<IEnumerable<MobileVersionModel>> GetLatest(CancellationToken ct);
}

internal class CosmosDbVersionRepository : IMobileVersionRepository
{
    private readonly Container _container;

    private readonly ILogger _logger;

    public CosmosDbVersionRepository(CosmosClient client, ILogger<CosmosDbVersionRepository> logger)
    {
        _logger = logger;
        _container = client.GetContainer("{database account name}", "{database name}");
    }

    public async Task<IEnumerable<MobileVersionModel>> GetLatest(CancellationToken ct)    
    {
        using FeedIterator<MobileVersionModel> iterator = _container.GetItemLinqQueryable<MobileVersionModel>()
            .ToFeedIterator();

        List<MobileVersionModel> results = [];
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
