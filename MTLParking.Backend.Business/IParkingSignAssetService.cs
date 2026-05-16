namespace MTLParking.Backend.Business;

public interface IParkingSignAssetService
{
    public Uri? GetUriFromCode(string code);
}
