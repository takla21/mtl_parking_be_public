namespace RequestsSignature.MtlParking;

/// <summary>
/// Signature options for a specific client.
/// Code taken from https://github.com/nventive/RequestsSignature/blob/3de587cefa3de9068fbebfc542e20d5c21721e5b/RequestsSignature.AspNetCore/RequestsSignatureOptions.cs#L8 avoiding any ASP.NETCore reference in the project.
/// </summary>
public class RequestsSignatureOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether the requests signature validation is disabled.
    /// </summary>
    public required bool Disabled { get; set; } = false;

    /// <summary>
    /// Gets individual <see cref="RequestsSignatureClientOptions"/>.
    /// </summary>
    public required RequestsSignatureClientOptions[] Clients { get; set; }

    /// <summary>
    /// Gets or sets the allowed lag of time in either direction (past/future)
    /// where the request is still configured valid.
    /// </summary>
    public required TimeSpan ClockSkew { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Gets or sets the name of the header that carries out signature information.
    /// </summary>
    public required string HeaderName { get; set; } = "X-RequestSignature";

    /// <summary>
    /// Gets or sets the header signature pattern,
    /// </summary>
    public required string SignaturePattern { get; set; } = "{ClientId}:{Nonce}:{Timestamp}:{SignatureBody}";
}

/// <summary>
/// Signature options for a specific client.
/// Code taken from https://github.com/nventive/RequestsSignature/blob/3de587cefa3de9068fbebfc542e20d5c21721e5b/RequestsSignature.AspNetCore/RequestsSignatureClientOptions.cs#L8 avoiding any ASP.NETCore reference in the project.
/// </summary>
public record RequestsSignatureClientOptions
{
    /// <summary>
    /// Gets or sets the client id.
    /// </summary>
    required public string ClientId { get; set; }

    /// <summary>
    /// Gets or sets the client secret.
    /// </summary>
    required public string ClientSecret { get; set; }

    /// <summary>
    /// Gets the ordered list of signature body source components used to compute
    /// the value that will be signed and create the signature body.
    /// </summary>
    public IList<string> SignatureBodySourceComponents { get; } = new List<string>();
}