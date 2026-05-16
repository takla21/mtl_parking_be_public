using Microsoft.AspNetCore.Mvc;
using System.Net;

public record ErrorResponseModel
{
    public required string RequestId { get; init; }

    public required string Message { get; init; }

    public bool IsOutsideOfCoverage { get; init; } = false;

    public static ObjectResult Create(HttpStatusCode statusCode, string message, string requestId, bool isOutsideOfCoverage = false)
    {
        var errorContent = new ErrorResponseModel()
        {
            RequestId = requestId,
            Message = message,
            IsOutsideOfCoverage = isOutsideOfCoverage,
        };

        return new ObjectResult(errorContent)
        {
            StatusCode = (int)statusCode,
        };
    }
}