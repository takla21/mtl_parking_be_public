using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace RequestsSignature.MtlParking;

/// <summary>
/// <see cref="INonceRepository"/> implementation that uses <see cref="IMemoryCache"/>.
/// Code taken from https://github.com/nventive/RequestsSignature/blob/3de587cefa3de9068fbebfc542e20d5c21721e5b/RequestsSignature.AspNetCore/Nonces/INonceRepository.cs avoiding any ASP.NETCore reference in the project.
/// </summary>
public class MemoryCacheNonceRepository : INonceRepository
{
    /// <summary>
    /// Gets the default key prefix.
    /// </summary>
    public const string DefaultKeyPrefix = "nonce-";

    private readonly IOptionsMonitor<RequestsSignatureOptions> _optionsMonitor;
    private readonly IMemoryCache _cache;
    private readonly string _keyPrefix;
    private RequestsSignatureOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="MemoryCacheNonceRepository"/> class.
    /// </summary>
    /// <param name="cache">The <see cref="IMemoryCache"/>.</param>
    /// <param name="options">The <see cref="RequestsSignatureOptions"/>.</param>
    /// <param name="keyPrefix">The prefix pre-pended to nonce when stored.</param>
    public MemoryCacheNonceRepository(
        IOptionsMonitor<RequestsSignatureOptions> options,
        IMemoryCache cache,
        string keyPrefix = DefaultKeyPrefix)
    {
        _optionsMonitor = options;
        _options = _optionsMonitor.CurrentValue;
        _cache = cache;
        _keyPrefix = keyPrefix;
        _optionsMonitor.OnChange(OnOptionsChange);
    }

    /// <inheritdoc />
    public void Add(string nonce)
        => _cache.Set(_keyPrefix + nonce, string.Empty, _options.ClockSkew.Add(_options.ClockSkew));

    /// <inheritdoc />
    public bool Exists(string nonce)
        => _cache.TryGetValue(_keyPrefix + nonce, out var _);

    private void OnOptionsChange(RequestsSignatureOptions options)
        => _options = options;
}
