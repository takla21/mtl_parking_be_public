using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IO;
using RequestsSignature.Core;

namespace RequestsSignature.MtlParking;

/// <summary>
/// <see cref="IRequestsSignatureValidationService"/> default implementation.
/// Code taken from https://github.com/nventive/RequestsSignature/blob/3de587cefa3de9068fbebfc542e20d5c21721e5b/RequestsSignature.AspNetCore/RequestsSignatureValidationService.cs avoiding any ASP.NETCore reference in the project.
/// </summary>
public class RequestsSignatureValidationService : IRequestsSignatureValidationService
{
    private readonly ISignatureBodySourceBuilder _signatureBodySourceBuilder;
    private readonly ISignatureBodySigner _signatureBodySigner;
    private readonly TimeProvider _clock;
    private readonly INonceRepository _nonceRepository;
    private readonly ILogger _logger;
    private readonly RecyclableMemoryStreamManager _memoryStreamManager = new RecyclableMemoryStreamManager();
    private RequestsSignatureOptions _options;
    private readonly IOptionsMonitor<RequestsSignatureOptions> _optionsMonitor;
    private Regex _signaturePatternParser;

    /// <summary>
    /// Initializes a new instance of the <see cref="RequestsSignatureValidationService"/> class.
    /// </summary>
    /// <param name="options">The <see cref="RequestsSignatureOptions"/>.</param>
    /// <param name="signatureBodySourceBuilder">The <see cref="ISignatureBodySourceBuilder"/>.</param>
    /// <param name="signatureBodySigner">The <see cref="ISignatureBodySigner"/>.</param>
    /// <param name="clock">The <see cref="ISystemClock"/> instance for time retrieval. Defaults to <see cref="SystemClock"/>.</param>
    /// <param name="nonceRepository">The <see cref="INonceRepository"/> to use. Defaults to <see cref="NullNonceRepository"/>.</param>
    /// <param name="logger">The <see cref="ILogger"/> to use. Defaults to <see cref="NullLogger"/>.</param>
    public RequestsSignatureValidationService(
        IOptionsMonitor<RequestsSignatureOptions> monitor,
        ISignatureBodySourceBuilder signatureBodySourceBuilder,
        ISignatureBodySigner signatureBodySigner,
        INonceRepository nonceRepository,
        ILogger<RequestsSignatureValidationService> logger,
        TimeProvider? clock = null)
    {
        _optionsMonitor = monitor;
        _options = monitor.CurrentValue;
        _signatureBodySourceBuilder = signatureBodySourceBuilder;
        _signatureBodySigner = signatureBodySigner;
        _nonceRepository = nonceRepository;
        _logger = logger;
        _clock = clock ?? TimeProvider.System;
        _signaturePatternParser = CalculateSignaturePatternParser();
    }

    /// <inheritdoc />
    public async Task<SignatureValidationResult> Validate(HttpRequest request)
    {
        if (_options != _optionsMonitor.CurrentValue)
        {
            _options = _optionsMonitor.CurrentValue;
            _signaturePatternParser = CalculateSignaturePatternParser();
        }

        if (request == null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var serverTimestamp = _clock.GetUtcNow().ToUnixTimeSeconds();
        SignatureValidationResult result;

        if (_options.Disabled)
        {
            result = new SignatureValidationResult(
                SignatureValidationResultStatus.Disabled,
                serverTimestamp);
            return result;
        }

        var headerValue = request.Headers[_options.HeaderName];
        if (string.IsNullOrWhiteSpace(headerValue))
        {
            result = new SignatureValidationResult(
                SignatureValidationResultStatus.HeaderNotFound,
                serverTimestamp);
            return result;
        }

        var signatureValue = headerValue.ToString().Trim();
        var headerMatch = _signaturePatternParser.Match(signatureValue);
        if (!headerMatch.Success)
        {
            result = new SignatureValidationResult(
                SignatureValidationResultStatus.HeaderParseError,
                serverTimestamp,
                signatureValue: signatureValue);
            return result;
        }

        var signatureComponents = new SignatureValueComponents
        {
            ClientId = headerMatch.Groups["ClientId"]!.Value,
            Nonce = headerMatch.Groups["Nonce"]!.Value,
            Timestamp = long.Parse(headerMatch.Groups["Timestamp"]?.Value ?? "0", CultureInfo.InvariantCulture),
            SignatureBody = headerMatch.Groups["SignatureBody"]!.Value,
        };

        var clientOptions = _options.Clients.FirstOrDefault(x => string.Equals(x.ClientId, signatureComponents.ClientId, StringComparison.Ordinal));
        if (clientOptions == null)
        {
            result = new SignatureValidationResult(
                SignatureValidationResultStatus.ClientIdNotFound,
                serverTimestamp,
                signatureValue: signatureValue,
                clientId: signatureComponents.ClientId);
            return result;
        }

        if (_nonceRepository.Exists(signatureComponents.Nonce))
        {
            result = new SignatureValidationResult(
                SignatureValidationResultStatus.NonceHasBeenUsedBefore,
                serverTimestamp,
                signatureValue: signatureValue,
                clientId: clientOptions.ClientId);
            return result;
        }

        if (Math.Abs(serverTimestamp - signatureComponents.Timestamp) > _options.ClockSkew.TotalSeconds)
        {
            result = new SignatureValidationResult(
                SignatureValidationResultStatus.TimestampIsOff,
                serverTimestamp,
                signatureValue: signatureValue,
                clientId: clientOptions.ClientId);
            return result;
        }

        var signatureBodySourceComponents = clientOptions.SignatureBodySourceComponents.Any()
            ? clientOptions.SignatureBodySourceComponents
            : DefaultConstants.SignatureBodySourceComponents;

        byte[]? body = null;
        if (signatureBodySourceComponents.Contains(SignatureBodySourceComponents.Body))
        {
            request.EnableBuffering();

            request.Body.Seek(0, SeekOrigin.Begin);
            using (var memoryStream = _memoryStreamManager.GetStream())
            {
                await request.Body.CopyToAsync(memoryStream);
                body = memoryStream.ToArray();
            }

            request.Body.Seek(0, SeekOrigin.Begin);
        }

        var signatureBodySourceParameters = new SignatureBodySourceParameters(
            request.Method,
            new Uri($"{request.Scheme}://{request.Host}{request.Path}{request.QueryString}"),
            request.Headers.ToDictionary(x => x.Key, x => x.Value.ToString()),
            signatureComponents.Nonce,
            signatureComponents.Timestamp,
            clientOptions.ClientId,
            signatureBodySourceComponents,
            body);

        var signatureBodySource = await _signatureBodySourceBuilder.Build(signatureBodySourceParameters);

        var signatureBodyParameters = new SignatureBodyParameters(signatureBodySource, clientOptions.ClientSecret);
        var signature = await _signatureBodySigner.Sign(signatureBodyParameters);

        if (!string.Equals(signature, signatureComponents.SignatureBody, StringComparison.Ordinal))
        {
            result = new SignatureValidationResult(
                SignatureValidationResultStatus.SignatureDoesntMatch,
                serverTimestamp,
                signatureValue: signatureValue,
                clientId: clientOptions.ClientId,
                computedSignature: signature,
                signatureBodySource: signatureBodySource);
            _logger.SignatureValidationFailed(result);
            return result;
        }

        _nonceRepository.Add(signatureComponents.Nonce);
        result = new SignatureValidationResult(
                SignatureValidationResultStatus.OK,
                serverTimestamp,
                signatureValue: signatureValue,
                clientId: clientOptions.ClientId,
                computedSignature: signature);
        _logger.SignatureValidationSucceeded(result);
        return result;
    }

    private Regex CalculateSignaturePatternParser()
    {
        if (string.IsNullOrWhiteSpace(_options.HeaderName))
        {
            throw new RequestsSignatureException(string.Format("Property {0} is null or empty.", nameof(_options.HeaderName)));
        }

        if (string.IsNullOrWhiteSpace(_options.SignaturePattern))
        {
            throw new RequestsSignatureException(string.Format("Property {0} is null or empty.", nameof(_options.SignaturePattern)));
        }

        if (!_options.Clients.Any())
        {
            throw new RequestsSignatureException(string.Format("No {0} has been defined.", nameof(_options.Clients)));
        }

        foreach (var clientOptions in _options.Clients)
        {
            if (string.IsNullOrEmpty(clientOptions.ClientId))
            {
                throw new RequestsSignatureException(string.Format("Property {0} is null or empty for a client.", nameof(clientOptions.ClientId)));
            }

            if (string.IsNullOrEmpty(clientOptions.ClientSecret))
            {
                throw new RequestsSignatureException(string.Format("Property {0} is null or empty for client {1}.", nameof(clientOptions.ClientSecret), clientOptions.ClientId));
            }
        }

        try
        {
            var signaturePatternParserRegExpression = Regex.Escape(_options.SignaturePattern)
                .Replace("\\{ClientId}", @"(?<ClientId>[^:]{1,64})", StringComparison.Ordinal)
                .Replace("\\{Nonce}", @"(?<Nonce>[^:]{1,64})", StringComparison.Ordinal)
                .Replace("\\{Timestamp}", @"(?<Timestamp>[\d]{1,12})", StringComparison.Ordinal)
                .Replace("\\{SignatureBody}", @"(?<SignatureBody>[^:]+)", StringComparison.Ordinal);
            return new Regex($"^{signaturePatternParserRegExpression}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        }
        catch (ArgumentException regexArgException)
        {
            throw new RequestsSignatureException(string.Format("Invalid {0} value {1}.", nameof(_options.SignaturePattern), regexArgException.Message), regexArgException);
        }
    }

    private struct SignatureValueComponents
    {
        required public string ClientId;

        required public string Nonce;

        required public long Timestamp;

        required public string SignatureBody;
    }
}
