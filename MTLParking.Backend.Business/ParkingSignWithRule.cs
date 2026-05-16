using MTLParking.Backend.Database;
using MTLParking.Backend.ExternalApis;

namespace MTLParking.Backend.Business;

public class ParkingSignWithRule
{
    public static ParkingSignWithRule FromSignAndRule(ParkingSign sign, Rule? rule)
    {
        return new ParkingSignWithRule()
        {
            Identifier = sign.Identifier,
            PostIdentifier = sign.PostIdentifier,
            Description = sign.Description,
            Code = sign.Code,
            Coordinates = sign.Coordinates,
            ImageUrl = sign.ImageUrl,
            AdditionalSign = sign.AdditionalSign,
            Rule = rule,
        };
    }

    public ParkingSignModel ToModel()
    {
        return new ParkingSignModel()
        {
            Identifier = Identifier,
            Description = Description,
            Code = Code,
            ImageUrl = ImageUrl,
            Rule = Rule?.ToModel(),
            AdditionalSign = AdditionalSign is null ? null : FromAdditionalSign(AdditionalSign),
        };
    }

    private static ParkingSignModel FromAdditionalSign(AdditionalParkingSign additionalSign)
    {
        return new ParkingSignModel()
        {
            Identifier = additionalSign.Identifier,
            Description = additionalSign.Description,
            Code = additionalSign.Code,
            ImageUrl = additionalSign.ImageUrl,
        };
    }

    required public int Identifier { get; init; }

    required public int PostIdentifier { get; init; }

    required public string Description { get; init; }

    required public string Code { get; init; }

    public required Coordinates Coordinates { get; init; }

    public Uri? ImageUrl { get; init; }

    public AdditionalParkingSign? AdditionalSign { get; init; }

    public Rule? Rule { get; init; }

    public override bool Equals(object? obj)
    {
        var other = obj as ParkingSignWithRule;
        return Identifier == other?.Identifier;
    }

    public override int GetHashCode() => Identifier.GetHashCode();
}
