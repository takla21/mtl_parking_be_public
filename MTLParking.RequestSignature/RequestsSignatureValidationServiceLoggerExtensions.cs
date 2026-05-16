using Microsoft.Extensions.Logging;

namespace RequestsSignature.MtlParking;

/// <summary>
/// Helper class that manages <see cref="ILogger"/> events for <see cref="RequestsSignatureValidationService"/>.
/// Code taken from https://github.com/nventive/RequestsSignature/blob/3de587cefa3de9068fbebfc542e20d5c21721e5b/RequestsSignature.AspNetCore/RequestsSignatureValidationServiceLoggerExtensions.cs avoiding any ASP.NETCore reference in the project.
/// </summary>
internal static class RequestsSignatureValidationServiceLoggerExtensions
{
    private const string SignatureValidationFailedMessageFormat = @"Request Signature Failed: {Status}
            ServerTimestamp: {ServerTimestamp}
            Signature: {SignatureValue}
            ClientId: {ClientId}
            ComputedSignature: {ComputedSignature}
            SignatureBodySource (Base64): {SignatureBodySource}";

    private static readonly Action<ILogger, SignatureValidationResultStatus, string, Exception?> _signatureValidationSucceeded =
        LoggerMessage.Define<SignatureValidationResultStatus, string>(
            LogLevel.Trace,
            new EventId(500, "SignatureValidationSucceeded"),
            @"Signature Validation Succeeded ({Status}). ClientId: {ClientId}");

    private static readonly Action<ILogger, SignatureValidationResultStatus, Exception?> _signatureValidationIgnored =
        LoggerMessage.Define<SignatureValidationResultStatus>(
            LogLevel.Information,
            new EventId(501, "SignatureValidationIgnored"),
            @"Signature validation ignored: {Status}");

    private static readonly Action<ILogger, SignatureValidationResultStatus, long, string, string, string, string, Exception?> _signatureValidationFailed =
        LoggerMessage.Define<SignatureValidationResultStatus, long, string, string, string, string>(
            LogLevel.Warning,
            new EventId(510, "SignatureValidationFailed"),
            SignatureValidationFailedMessageFormat);

    /// <summary>
    /// Logs a successful signature validation.
    /// </summary>
    /// <param name="logger">The <see cref="ILogger"/>.</param>
    /// <param name="result">The <see cref="SignatureValidationResult"/>.</param>
    /// <param name="ex">The <see cref="Exception"/>, if any.</param>
    public static void SignatureValidationSucceeded(this ILogger logger, SignatureValidationResult result, Exception? ex = null)
    {
        _signatureValidationSucceeded(
            logger,
            result?.Status ?? SignatureValidationResultStatus.OK,
            result?.ClientId ?? string.Empty,
            ex);
    }

    /// <summary>
    /// Logs an ignored signature validation.
    /// </summary>
    /// <param name="logger">The <see cref="ILogger"/>.</param>
    /// <param name="result">The <see cref="SignatureValidationResult"/>.</param>
    /// <param name="ex">The <see cref="Exception"/>, if any.</param>
    public static void SignatureValidationIgnored(this ILogger logger, SignatureValidationResult result, Exception? ex = null)
    {
        _signatureValidationIgnored(
            logger,
            result?.Status ?? SignatureValidationResultStatus.Disabled,
            ex);
    }

    /// <summary>
    /// Logs a failed signature validation.
    /// </summary>
    /// <param name="logger">The <see cref="ILogger"/>.</param>
    /// <param name="result">The <see cref="SignatureValidationResult"/>.</param>
    /// <param name="ex">The <see cref="Exception"/>, if any.</param>
    public static void SignatureValidationFailed(this ILogger logger, SignatureValidationResult result, Exception? ex = null)
    {
        _signatureValidationFailed(
            logger,
            result?.Status ?? SignatureValidationResultStatus.InternalError,
            result?.ServerTimestamp ?? 0,
            result?.SignatureValue ?? string.Empty,
            result?.ClientId ?? string.Empty,
            result?.ComputedSignature ?? string.Empty,
            result?.SignatureBodySource == null ? string.Empty : Convert.ToBase64String(result.SignatureBodySource),
            ex);
    }
}
