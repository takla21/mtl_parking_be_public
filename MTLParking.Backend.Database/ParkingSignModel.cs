using Newtonsoft.Json;

namespace MTLParking.Backend.Database;

public record ParkingSignModel
{
    [JsonProperty("id")]
    required public int Identifier { get; init; }

    required public string Description { get; init; }

    required public string Code { get; init; }

    required public Uri? ImageUrl { get; init; }

    public RuleModel? Rule { get; init; }

    public ParkingSignModel? AdditionalSign { get; init; }
}
