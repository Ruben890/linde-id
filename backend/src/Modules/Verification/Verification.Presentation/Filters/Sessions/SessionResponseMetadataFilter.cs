using System.Globalization;
using System.Net;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Sessions.Responses;
using Microsoft.AspNetCore.Http;

namespace Verification.Presentation.Filters.Sessions;

public sealed class SessionResponseMetadataFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var response = await next(context);
        if (response is Result<SessionSnapshot> { IsSuccess: true, Value: not null } result)
        {
            context.HttpContext.Response.Headers.ETag = $"\"{result.Value.Version.ToString(CultureInfo.InvariantCulture)}\"";
            if (result.StatusCode == (int)HttpStatusCode.Created)
            {
                context.HttpContext.Response.Headers.Location = $"{context.HttpContext.Request.PathBase}{context.HttpContext.Request.Path.Value!.TrimEnd('/')}/{result.Value.VerificationId}";
            }
        }

        return response;
    }
}
