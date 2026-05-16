using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RequestsSignature.MtlParking;
using System.Net;

namespace MTLParking.Backend.Functions;

public static class RequestsSignatureValidationServiceExtensions
{
    public static async Task<ObjectResult?> VerifyHmacSignature(this IRequestsSignatureValidationService service, HttpRequest request, string requestIdentifier)
    {
        var validationResult = await service.Validate(request);

        if (validationResult.Status != SignatureValidationResultStatus.OK)
        {
            var messageTemplate = "HMAC Authentication failed due to {0}";
            return ErrorResponseModel.Create(HttpStatusCode.Unauthorized, string.Format(messageTemplate, validationResult.Status), requestId: requestIdentifier);
        }

        return default;
    }
}
