namespace RequestsSignature.MtlParking;

/// <summary>
/// Manages the storage for requests signature nonce.
/// Code taken from https://github.com/nventive/RequestsSignature/blob/3de587cefa3de9068fbebfc542e20d5c21721e5b/RequestsSignature.AspNetCore/INonceRepository.cs avoiding any ASP.NETCore reference in the project.
/// </summary>
public interface INonceRepository
{
    /// <summary>
    /// Adds a new incoming nonce.
    /// </summary>
    /// <param name="nonce">The nonce to add.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    void Add(string nonce);

    /// <summary>
    /// Indicates whether the nonce has been stored previously.
    /// </summary>
    /// <param name="nonce">The nonce to check.</param>
    /// <returns>true if the nonce was stored previously, false otherwise.</returns>
    bool Exists(string nonce);
}
