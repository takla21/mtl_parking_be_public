namespace MTLParking.Backend.ExternalApis;

public sealed class ParkingSignData
{
    public ParkingSignData(
        int identifier,
        int postIdentifier,
        string description,
        string code,
        bool isVisible,
        string? district,
        Coordinates coordinates,
        int? arrowIdPost,
        Uri? imageUrl)
    {
        Identifier = identifier;
        PostIdentifier = postIdentifier;
        Description = description;
        Code = code;
        IsVisible = isVisible;
        District = district;
        Coordinates = coordinates;
        ArrowIdPost = arrowIdPost;
        ImageUrl = imageUrl;
    }

    public int Identifier { get; }

    public int PostIdentifier { get; }

    public string Description { get; }

    public string Code { get; }

    public bool IsVisible { get; }

    public string? District { get; }

    public Coordinates Coordinates { get; }

    public bool isPanonceau => Code.ToLower().StartsWith("px-");

    public int? ArrowIdPost { get; }

    public Uri? ImageUrl { get; }
}