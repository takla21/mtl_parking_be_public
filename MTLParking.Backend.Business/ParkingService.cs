using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MTLParking.Backend.ExternalApis;
using MTLParking.Backend.Database;

namespace MTLParking.Backend.Business;

public interface IParkingService
{
    Task<IEnumerable<ParkingSignData>> Get(CancellationToken ct);
}

public class ParkingService : IParkingService
{
    private readonly IMontrealRepository _montrealRepository;
    private readonly IDataCachingRepository _cachingRepository;
    private readonly IParkingSignAssetService _parkingSignAssetService;
    private readonly MontrealDataConfiguration _parkingsConfiguration;
    private readonly JsonSerializerOptions _jsonSerializerOptions;
    private readonly ILogger _logger;

    public ParkingService(IMontrealRepository repository, IConfiguration configuration, IDataCachingRepository dataCachingRepository, IParkingSignAssetService parkingSignAssetService, ILogger<ParkingService> logger)
    {
        _montrealRepository = repository;
        _cachingRepository = dataCachingRepository;
        _parkingSignAssetService = parkingSignAssetService;
        _logger = logger;
        _parkingsConfiguration = configuration.GetSection("ParkingsResources").Get<MontrealDataConfiguration>()!;
        _jsonSerializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
    }

    public async Task<IEnumerable<ParkingSignData>> Get(CancellationToken ct)
    {
        var result = await ExtractParkings(ct);
        // Ensure that we're only processing parkings if there were changes.
        if (!result.HasAnyChanges)
        {
            return Array.Empty<ParkingSignData>();
        }

        var parkingsRaw = JsonSerializer.Deserialize<ResultData<ParkingDataRaw>>(result.Data, options: _jsonSerializerOptions);
        if (parkingsRaw == null)
        {
            return Enumerable.Empty<ParkingSignData>();
        }

        var validFileName = new Dictionary<string, Uri?>();

        return parkingsRaw.Features.Select(x => new ParkingSignData(
            identifier: x.Properties.Identifier,
            postIdentifier: x.Properties.PostIdentifier,
            description: x.Properties.Description,
            code: x.Properties.Code,
            isVisible: x.Properties.DescriptionVisibility is not null && (x.Properties.DescriptionVisibility.Equals("Réel", StringComparison.OrdinalIgnoreCase) || x.Properties.DescriptionVisibility.Equals("En conception", StringComparison.OrdinalIgnoreCase)),
            district: x.Properties.District?.ToLower().Replace(" ", ""),
            coordinates: new Coordinates(longitude: x.Geometry.Coordinates[0], latitude: x.Geometry.Coordinates[1]),
            arrowIdPost: x.Properties.ArrowPost,
            imageUrl: _parkingSignAssetService.GetUriFromCode(x.Properties.Code)
        ));
    }

    private async Task<ParkingUpdateInformation> ExtractParkings(CancellationToken ct)
    {
        var parkingsTask = _montrealRepository.GetDatasetFile(
            ct: ct,
            dataset: _parkingsConfiguration.Dataset,
            resource: _parkingsConfiguration.Resource,
            fileName: _parkingsConfiguration.FileName
        );
        var previousDataTask = _cachingRepository.GetCurrent(ct);

        await Task.WhenAll(parkingsTask, previousDataTask);

        // Extracting the byte[] of the stream to ensure it can be acessible multiple times.
        using var ms = new MemoryStream();
        parkingsTask.Result.CopyTo(ms);
        var dataBytes = ms.ToArray();

#if DEBUG
        var hasAnyChanges = true;
#else
        // Encrypt the data with sha256 to shorten the value to compare.
        using var encrypt = System.Security.Cryptography.SHA256.Create();
        var newData = await encrypt.ComputeHashAsync(ms, ct);

        var hasAnyChanges = previousDataTask.Result is null || !Enumerable.SequenceEqual(newData, previousDataTask.Result);
        if (hasAnyChanges)
        {
            await _cachingRepository.SetCurrent(ct, newData);
        }
#endif

        return new ParkingUpdateInformation(
            HasAnyChanges: hasAnyChanges,
            Data: dataBytes
        );
    }

    private record ParkingUpdateInformation(bool HasAnyChanges, byte[] Data) { }

    private record ParkingPropertiesData
    {
        public ParkingPropertiesData()
        {
        }

        [JsonPropertyName("PANNEAU_ID_PAN")]
        required public int Identifier { get; init; }

        [JsonPropertyName("POTEAU_ID_POT")]
        required public int PostIdentifier { get; init; }

        [JsonPropertyName("DESCRIPTION_RPA")]
        required public string Description { get; init; }

        [JsonPropertyName("CODE_RPA")]
        required public string Code { get; init; }

        [JsonPropertyName("DESCRIPTION_REP")]
        public string? DescriptionVisibility { get; init; }

        [JsonPropertyName("NOM_ARROND")]
        public string? District { get; init; }

        [JsonPropertyName("POSITION_POP")]
        required public int PostPosition { get; init; }

        [JsonPropertyName("FLECHE_PAN")]
        public int? ArrowPost { get; init; }
    }

    private record ParkingDataRaw(ParkingPropertiesData Properties, FeaturePointItemBase Geometry)
    {
    }
}
