using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace MTLParking.Backend.ExternalApis;

public static class ExternalApisConfiguration
{
    public static IServiceCollection RegisterRefitRepositories(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddRefitClient<IMontrealRepository>()
            .ConfigureHttpClient(c => c.BaseAddress = new Uri(configuration.GetSection("Montreal:BaseUrl").Value!));

        return services;
    }
}

