using Refit;

namespace MTLParking.Backend.ExternalApis;

public interface IMontrealRepository
{
    [Get("/dataset/{dataset}/resource/{resource}/download/{fileName}")]
    Task<Stream> GetDatasetFile(CancellationToken ct, string dataset, string resource, string fileName);
}