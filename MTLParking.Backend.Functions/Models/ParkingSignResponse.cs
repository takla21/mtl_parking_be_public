using MTLParking.Backend.Database;

namespace MTLParking.Backend.Functions;

public class ParkingSignResponse
{
    public static ParkingSignResponse FromModel(ParkingSignModel model)
    {
        return new ParkingSignResponse()
        {
            Identifier = model.Identifier,
            Description = model.Description,
            Code = model.Code,
            ImageUrl = model.ImageUrl,
            Rule = model.Rule is null ? null : RuleResponse.FromModel(model.Rule),
            AdditionalSign = model.AdditionalSign == null ? null : FromModel(model.AdditionalSign),
        };
    }

    required public int Identifier { get; init; }

    required public string Description { get; init; }

    required public string Code { get; init; }

    required public Uri? ImageUrl { get; init; }

    public RuleResponse? Rule { get; init; }

    public ParkingSignResponse? AdditionalSign { get; init; }
}
