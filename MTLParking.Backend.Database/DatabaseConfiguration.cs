using Microsoft.Extensions.DependencyInjection;

namespace MTLParking.Backend.Database;

public static class DatabaseConfiguration
{
    public static IServiceCollection RegisterDatabaseRepositories(this IServiceCollection services)
    {
        return services.AddSingleton<IParkingSpotRepository, CosmosDbParkingSpotRepository>()
            .AddSingleton<IDistrictsRepository, CosmosDbDistrictsRepository>()
            .AddSingleton<IDataCachingRepository, CosmosDbDataCachingRepository>()
            .AddSingleton<IMobileVersionRepository, CosmosDbVersionRepository>();
    }
}
