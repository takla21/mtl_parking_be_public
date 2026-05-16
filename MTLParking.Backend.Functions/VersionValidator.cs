using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using MTLParking.Backend.Business;
using RequestsSignature.MtlParking;
using System.Net;

namespace MTLParking.Backend.Functions;

public class VersionValidator
{
    private readonly ILogger<VersionValidator> _logger;
    private readonly IRequestsSignatureValidationService _signatureValidationService;
    private readonly IVersionCheckService _versionService;

    public VersionValidator(ILogger<VersionValidator> logger, IRequestsSignatureValidationService signatureValidationService, IVersionCheckService versionService)
    {
        _logger = logger;
        _signatureValidationService = signatureValidationService;
        _versionService = versionService;
    }

    [Function("validate")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Anonymous, "get")] HttpRequest req, CancellationToken ct)
    {
        var startTime = DateTimeOffset.UtcNow;
        _logger.LogDebug("Start execution of ForceUpdate at {startTime}", startTime);

        var requestIdentifier = Guid.NewGuid().ToString();
        try
        {

            // Ensure this httprequest is authorized. Mostly to avoid unnecessary database query costs.
            var hmacErrorResult = await _signatureValidationService.VerifyHmacSignature(req, requestIdentifier);
            if (hmacErrorResult != null)
            {
                if (hmacErrorResult.Value is ErrorResponseModel response)
                {
                    _logger.LogWarning(response.Message);
                }

                return hmacErrorResult;
            }

            _logger.LogInformation("HMAC verison has been passed! Time to check the minimal version supported");

            var version = req.Query["version"][0]!;
            var isValidVersion = await _versionService.IsVersionValid(ct, version);

            _logger.LogInformation("Version has been checked. Is the version valid? isValidVersion={isValidVersion}", isValidVersion);

            return new OkObjectResult(isValidVersion);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Request {identifier} failed...", requestIdentifier);
            return ErrorResponseModel.Create(HttpStatusCode.InternalServerError, string.Format("Something went wrong while fetching streets. Request Id = {0} for more details.", requestIdentifier), requestId: requestIdentifier);
        }
    }
}
