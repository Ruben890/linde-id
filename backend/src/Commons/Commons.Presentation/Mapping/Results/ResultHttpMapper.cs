using System.Net;
using Commons.Application.DTOs.Results;
using Commons.Application.Interfaces.Results;
using Commons.Contracts.Http;
using Microsoft.AspNetCore.Http;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace Commons.Presentation.Mapping.Results;

public static class ResultHttpMapper
{
    public static IResult Map(IResultContract result, HttpContext context)
    {
        if (result.IsSuccess)
        {
            if (result.StatusCode == (int)HttpStatusCode.NoContent)
            {
                return HttpResults.NoContent();
            }

            return HttpResults.Json((object)result, statusCode: result.StatusCode);
        }

        return HttpResults.Problem(statusCode: result.StatusCode, title: result.Code, type: $"urn:identity:problem:{result.Code}",
            extensions: new Dictionary<string, object?>
            {
                ["code"] = result.Code,
                ["correlationId"] = context.Items[ApiProtocol.CorrelationItem],
                ["retryable"] = result.Retryable
            });
    }

    public static IResult Problem(HttpContext context, int statusCode, string code, bool retryable = false) =>
        Map(Result<object>.Failure((HttpStatusCode)statusCode, code, retryable), context);
}
