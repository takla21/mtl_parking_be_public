using MTLParking.Backend.Database;

namespace MTLParking.Backend.Functions;

internal class AzureVersionService : IVersionService
{
    public AzureVersionService()
    {
        Current = GenerateVersion();
    }

    public string Current { get; }

    private string GenerateVersion()
    {
#if RELEASE
        return "--version--";
#else
        return "debug";
#endif
    }
}
