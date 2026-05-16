using Microsoft.AspNetCore.Http;

namespace RequestsSignature.MtlParking;

/// <summary>
/// Validates signature of <see cref="HttpRequest"/>.
/// Code taken from https://github.com/nventive/RequestsSignature/blob/3de587cefa3de9068fbebfc542e20d5c21721e5b/RequestsSignature.AspNetCore/IRequestsSignatureValidationService.cs avoiding any ASP.NETCore reference in the project.
/// </summary>
public interface IRequestsSignatureValidationService
{
    /// <summary>
    /// Validates a <paramref name="request"/>.
    /// </summary>
    /// <param name="request">The <see cref="HttpRequest"/> to validate.</param>
    /// <returns>The <see cref="SignatureValidationResult"/>.</returns>
    Task<SignatureValidationResult> Validate(HttpRequest request);
}
