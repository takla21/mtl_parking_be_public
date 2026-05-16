using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using MTLParking.Backend.ExternalApis;

namespace MTLParking.Backend.Business;

public interface IStreetService
{
    Task<IEnumerable<StreetData>> Get(CancellationToken ct);
}

public class StreetService : IStreetService
{
    private readonly IMontrealRepository _repository;
    private readonly IStreetMergerService _merger;
    private readonly MontrealDataConfiguration _streetsConfiguration;
    private readonly MontrealDataConfiguration _streetsSideConfiguration;
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    public StreetService(IMontrealRepository repository, IStreetMergerService merger, IConfiguration configuration)
    {
        _repository = repository;
        _merger = merger;
        _streetsConfiguration = configuration.GetSection("StreetsResources").Get<MontrealDataConfiguration>()!;
        _streetsSideConfiguration = configuration.GetSection("StreetsSidesResources").Get<MontrealDataConfiguration>()!;
        _jsonSerializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
    }

    const string _streetNameToDiscard = "Non-nommée";

    public async Task<IEnumerable<StreetData>> Get(CancellationToken ct)
    {
        var streetsTask = _repository.GetDatasetFile(
            ct: ct,
            dataset: _streetsConfiguration.Dataset,
            resource: _streetsConfiguration.Resource,
            fileName: _streetsConfiguration.FileName
        );
        var sidesTask = _repository.GetDatasetFile(
            ct: ct,
            dataset: _streetsSideConfiguration.Dataset,
            resource: _streetsSideConfiguration.Resource,
            fileName: _streetsSideConfiguration.FileName
        );

        await Task.WhenAll(streetsTask, sidesTask);

        var streestRaw = await JsonSerializer.DeserializeAsync<ResultData<StreetDataRaw>>(streetsTask.Result, options: _jsonSerializerOptions, cancellationToken: ct);
        if (streestRaw == null)
        {
            return Array.Empty<StreetData>();
        }

        var sidesRaw = await JsonSerializer.DeserializeAsync<ResultData<StreetSideDataRaw>>(sidesTask.Result, options: _jsonSerializerOptions, cancellationToken: ct);
        var sidesByStreet = sidesRaw!.Features.GroupBy(s => s.Properties.StreetIdentifier).Select(x => KeyValuePair.Create(x.Key, x.AsEnumerable())).ToDictionary();

        return _merger.MergeStreets(streestRaw.Features
            .Select(street =>
            {
                if (!sidesByStreet.TryGetValue(street.Properties.Identifier, out var sides))
                {
                    return null;
                }

                var actualNumbers = GetAppropriateStartEndNumbers(
                    leftStart: street.Properties.StartNumberLeft,
                    leftEnd: street.Properties.EndNumberLeft,
                    rightStart: street.Properties.StartNumberRight,
                    rightEnd: street.Properties.EndNumberRight
                );

                var areBothSideNoNumbers = actualNumbers.Start == actualNumbers.End && actualNumbers.Start == 0;

                StreetSideData? left = null, right = null;
                foreach (var side in sides)
                {
                    IEnumerable<double[]> coordinates;

                    switch (side.Geometry.Type)
                    {
                        case "LineString":
                            coordinates = side.Geometry.Coordinates.Select(x => x.Deserialize<double[]>(_jsonSerializerOptions)!);
                            break;
                        case "MultiLineString":
                            coordinates = side.Geometry.Coordinates.SelectMany(x => x.Deserialize<IEnumerable<double[]>>(_jsonSerializerOptions)!);
                            break;
                        default:
                            throw new InvalidDataException(string.Format("Unexpected geometry type {type}", side.Geometry.Type));
                    }

                    var isLeft = side.Properties.Side == "Gauche";

                    var isOnMedianStripSide = false;

                    if (street.Properties.Type?.Equals("boulevard", StringComparison.OrdinalIgnoreCase) ?? false)
                    {
                        if (areBothSideNoNumbers)
                        {
                            if (street.Properties.Direction != 0)
                            {
                                isOnMedianStripSide = (street.Properties.Direction > 0 && isLeft) || (street.Properties.Direction < 0 && !isLeft);
                            }
                        }
                        else
                        {
                            isOnMedianStripSide = side.Properties.StartNumber == side.Properties.EndNumber && side.Properties.StartNumber == 0;
                        }
                    }

                    var s = new StreetSideData(
                        coordinates: coordinates.Select(x => new Coordinates(longitude: x[0], latitude: x[1])),
                        isOnMedianStripSide: isOnMedianStripSide,
                        startNumber: side.Properties.StartNumber,
                        endNumber: side.Properties.EndNumber,
                        direction: side.Properties.Direction
                    );

                    if (isLeft)
                    {
                        left = s;
                    }
                    else
                    {
                        right = s;
                    }
                }

                // Discard any street that does not have sides.
                if (left == null && right == null)
                {
                    return null;
                }

                return new StreetData(
                    identifier: street.Properties.Identifier.ToString(CultureInfo.InvariantCulture),
                    direction: street.Properties.Direction,
                    leftDistrict: GetDistrict(street.Properties.LeftBorough) ?? street.Properties.LeftMunicipality,
                    rightDistrict: GetDistrict(street.Properties.RightBorough) ?? street.Properties.RightMunicipality,
                    name: street.Properties.Name,
                    type: street.Properties.Type,
                    isParkingPossible: (street.Properties.Position == 5 || street.Properties.Position == 6) && street.Properties.Class != 1 && street.Properties.Class != 3 && street.Properties.Class != 4 && street.Properties.Class != 8 && street.Properties.Class != 9, // Don't allow parking on viaduc, bridges and tunnels.
                    coordinates: street.Geometry.Coordinates.Select(x => new Coordinates(longitude: x[0], latitude: x[1])),
                    startNumber: actualNumbers.Start,
                    endNumber: actualNumbers.End,
                    left: left,
                    right: right
                );
            })
            .Where(x => x != null)
            .Cast<StreetData>()
        );
    }

    private string? GetDistrict(string? districtRaw)
    {
        var prettyDistrict = districtRaw?.ToLower().Replace(" ", "");
        if (prettyDistrict?.Equals("n/a", StringComparison.OrdinalIgnoreCase) ?? false)
        {
            prettyDistrict = null;
        }
        return prettyDistrict;
    }

    private (int Start, int End) GetAppropriateStartEndNumbers(int leftStart, int leftEnd, int rightStart, int rightEnd)
    {
        var isLeftUndefined = leftStart == leftEnd && leftStart == 0;
        var isRightUndefined = rightStart == rightEnd && rightStart == 0;

        // If both are undefined, don't waste time and simply return 0s
        if (isLeftUndefined && isRightUndefined)
        {
            return (Start: 0, End: 0);
        }

        var finalStart = 0;
        var finalEnd = 0;

        // If both are undefined, we must merged them together properly.
        if (isLeftUndefined == isRightUndefined)
        {
            // Assuming we prioritize order on the left. (It may be possible we would want to prioritize the right side if it's what was already taken earlier)
            var isAscending = leftEnd - leftStart > 0;

            var isLeftStartHigher = leftStart >= rightStart;
            finalStart = isAscending == isLeftStartHigher ? rightStart : leftStart;

            var isLeftEndHigher = leftEnd >= rightEnd;
            finalEnd = isAscending == isLeftStartHigher ? leftEnd : rightEnd;
        }
        else
        {
            finalStart = isLeftUndefined ? rightStart : leftStart;
            finalEnd = isLeftUndefined ? rightEnd : leftEnd;
        }

        return (Start: finalStart, End: finalEnd);
    }

    private record StreetSidePropertiesData
    {
        public StreetSidePropertiesData()
        {
        }

        [JsonPropertyName("ID_TRC")]
        required public int StreetIdentifier { get; init; }

        [JsonPropertyName("DEBUT_ADRESSE")]
        public int StartNumber { get; init; }

        [JsonPropertyName("FIN_ADRESSE")]
        public int EndNumber { get; init; }

        [JsonPropertyName("SENS_CIR")]
        required public int Direction { get; init; }

        [JsonPropertyName("COTE")]
        public string? Side { get; init; }
    }

    private record StreetSideDataRaw(StreetSidePropertiesData Properties, DynamicFeatureItemBase Geometry)
    {
    }

    private record StreetPropertiesData
    {
        public StreetPropertiesData()
        {
        }

        [JsonPropertyName("ID_TRC")]
        required public int Identifier { get; init; }

        [JsonPropertyName("DEB_DRT")]
        public int StartNumberRight { get; init; }

        [JsonPropertyName("FIN_DRT")]
        public int EndNumberRight { get; init; }

        [JsonPropertyName("DEB_GCH")]
        public int StartNumberLeft { get; init; }

        [JsonPropertyName("FIN_GCH")]
        public int EndNumberLeft { get; init; }

        [JsonPropertyName("ARR_GCH")]
        public string? LeftBorough { get; init; }

        [JsonPropertyName("ARR_DRT")]
        public string? RightBorough { get; init; }

        [JsonPropertyName("LIM_GCH")]
        public string? LeftMunicipality { get; init; }

        [JsonPropertyName("LIM_DRT")]
        public string? RightMunicipality { get; init; }

        [JsonPropertyName("SENS_CIR")]
        required public int Direction { get; init; }

        [JsonPropertyName("NOM_VOIE")]
        required public string Name { get; init; }

        [JsonPropertyName("Classe")]
        required public int Class { get; init; }

        required public int Position { get; init; }

        [JsonPropertyName("TYP_VOIE")]
        public string? Type { get; init; }
    }

    private record StreetDataRaw(StreetPropertiesData Properties, FeatureLineItemBase Geometry)
    {
    }
}
