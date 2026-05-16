using Azure.Storage.Blobs;
using Microsoft.Extensions.Logging;
using MTLParking.Backend.Business;

namespace MTLParking.Backend.Functions;

public class ParkingSignAssetService : IParkingSignAssetService
{
    private readonly BlobContainerClient _blobClient;
    private readonly ILogger _logger;
    private readonly Dictionary<string, Uri?> _validFileName;

    public ParkingSignAssetService(IAzureFactory azureFactory, ILogger<ParkingSignAssetService> logger)
    {
        _blobClient = azureFactory.CreateBlobContainerClient("images", alwaysUseStorage: true);
        _logger = logger;
        _validFileName = new Dictionary<string, Uri?>();
    }

    public Uri? GetUriFromCode(string code)
    {
        var codeToProcess = code.ToUpper();
        var codeWithoutHypen = code.Split('-');

        // If the current code has more than 2 '-', remove the last one as its associate image only exists for the first two part.
        if (codeWithoutHypen.Length > 2)
        {
            codeToProcess = codeWithoutHypen[0] + "-" + codeWithoutHypen[1];
        }

        // To avoid recalculating the path for all parkings.
        if (_validFileName.TryGetValue(codeToProcess, out var existingUrl))
        {
            return existingUrl;
        }

        // By default, let's fetch the jpeg one if possible.
        var client = _blobClient.GetBlobClient(codeToProcess + ".JPG");
        if (client.Exists())
        {
            return _validFileName[codeToProcess] = client.Uri;
        }

        // Otherwise, there should be a gif file associated to this code.
        client = _blobClient.GetBlobClient(codeToProcess + ".GIF");
        if (client.Exists())
        {
            return _validFileName[codeToProcess] = client.Uri;
        }

        // Some files has _ at the start
        client = _blobClient.GetBlobClient("_" + codeToProcess + ".GIF");
        if (client.Exists())
        {
            return _validFileName[codeToProcess] = client.Uri;
        }

        _logger.LogDebug("Couldn't find the associate image for {code}", code);

        return _validFileName[codeToProcess] = null;
    }
}
