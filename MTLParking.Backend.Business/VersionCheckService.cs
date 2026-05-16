using MTLParking.Backend.Database;

namespace MTLParking.Backend.Business;

public interface IVersionCheckService
{
    Task<bool> IsVersionValid(CancellationToken ct, string version);
}

public class MobileVersionCheckService : IVersionCheckService
{
    private readonly IMobileVersionRepository _versionRepository;

    public MobileVersionCheckService(IMobileVersionRepository versionRepository)
    {
        _versionRepository = versionRepository;
    }

    public async Task<bool> IsVersionValid(CancellationToken ct, string version)
    {
        var versions = await _versionRepository.GetLatest(ct);

        var lastVersion = versions
            .Where(x => x.StartDate <= DateTimeOffset.UtcNow)
            .OrderByDescending(x => x.StartDate)
            .FirstOrDefault();

        if (lastVersion == null)
        {
            return true;
        }

        var current = Version.Parse(version);
        var minimal = Version.Parse(lastVersion.Version);

        return current >= minimal;
    }
}
