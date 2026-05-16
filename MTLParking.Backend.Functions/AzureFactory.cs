using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;

namespace MTLParking.Backend.Functions;

public interface IAzureFactory
{
    public BlobContainerClient CreateBlobContainerClient(string containerName, bool alwaysUseStorage = false);

    public QueueClient CreateQueueClient(string queueName, bool alwaysUseStorage = false);
}

public record AzureFactoryConfiguration
{
    public string? ConnectionString { get; init; }

    public string? StorageName { get; init; }

    public required bool UseConnectionString { get; init; }
}

public class AzureFactory : IAzureFactory
{
    private readonly AzureFactoryConfiguration _configuration;
    private readonly string _baseUrlFormat = "https://{0}.{1}.core.windows.net";

    public AzureFactory(AzureFactoryConfiguration configuration)
    {
        _configuration = configuration;
    }

    public BlobContainerClient CreateBlobContainerClient(string containerName, bool alwaysUseStorage = false)
    {
        if (alwaysUseStorage || !_configuration.UseConnectionString)
        {
            var baseUrl = string.Format(_baseUrlFormat, _configuration.StorageName!, "blob");
            return new BlobContainerClient(new Uri(baseUrl + "/" + containerName), new DefaultAzureCredential());
        }
        else
        {
            return new BlobContainerClient(_configuration.ConnectionString, containerName);
        }
    }

    public QueueClient CreateQueueClient(string queueName, bool alwaysUseStorage = false)
    {
        QueueServiceClient client;
        if (alwaysUseStorage || !_configuration.UseConnectionString)
        {
            var baseUrl = string.Format(_baseUrlFormat, _configuration.StorageName!, "queue");
            client = new QueueServiceClient(new Uri(baseUrl), new DefaultAzureCredential());
        }
        else
        {
            client = new QueueServiceClient(_configuration.ConnectionString);
        }

        return client.GetQueueClient(queueName);
    }
}