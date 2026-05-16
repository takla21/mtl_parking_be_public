using MTLParking.Backend.ExternalApis;
namespace MTLParking.Backend.Business;

public record ParkingSign
{
    public static ParkingSign fromData(ParkingSignData data, ParkingSignData? additional = null)
    {
        return new ParkingSign()
        {
            Identifier = data.Identifier,
            PostIdentifier = data.PostIdentifier,
            Description = data.Description,
            Code = data.Code,
            District = data.District!,
            Coordinates = data.Coordinates,
            CartesianCoordinates = data.Coordinates.ConvertLatLngToCartesian(),
            ArrowIdPost = data.ArrowIdPost,
            ImageUrl = data.ImageUrl,
            AdditionalSign = additional == null ? null : AdditionalParkingSign.FromData(additional),
        };
    }

    public required int Identifier { get; init; }

    public required int PostIdentifier { get; init; }

    public required string Description { get; init; }

    public required string Code { get; init; }

    public required string District { get; init; }

    public required Coordinates Coordinates { get; init; }

    public required Vector3 CartesianCoordinates { get; init; }

    public int? ArrowIdPost { get; init; }

    public Uri? ImageUrl { get; init; }

    public AdditionalParkingSign? AdditionalSign { get; init; }

    public bool? IsArrowPostLeft
    {
        get
        {
            if (ArrowIdPost == null || ArrowIdPost == 0 || ArrowIdPost == 1 || ArrowIdPost == 8)
            {
                return null;
            }

            return ArrowIdPost % 2 == 0;
        }
    }

    public bool? IsArrowPostForward
    {
        get
        {
            if (ArrowIdPost == null)
            {
                return null;
            }

            if (ArrowIdPost == 1 || ArrowIdPost == 9 || (ArrowIdPost >= 4 && ArrowIdPost <= 7))
            {
                return true;
            }

            if (ArrowIdPost == 11)
            {
                return false;
            }

            return null;
        }
    }
}

public record AdditionalParkingSign
{
    public static AdditionalParkingSign FromData(ParkingSignData data)
    {
        return new AdditionalParkingSign()
        {
            Identifier = data.Identifier,
            Description = data.Description,
            Code = data.Code,
            ImageUrl = data.ImageUrl,
        };
    }

    public required int Identifier { get; init; }

    public required string Description { get; init; }

    public required string Code { get; init; }

    public Uri? ImageUrl { get; init; }
}