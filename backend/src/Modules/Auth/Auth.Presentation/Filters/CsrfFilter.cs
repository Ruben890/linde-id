using Microsoft.AspNetCore.Authentication;
using Auth.Presentation.Security;
using System.Net;
using Commons.Application.DTOs.Results;
using Microsoft.AspNetCore.Antiforgery;

namespace Auth.Presentation.Filters;

public sealed class CsrfFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var scheme = context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<PortalSessionMetadata>()?.Scheme ?? AdminProtocol.Scheme;
        var authentication = await context.HttpContext.AuthenticateAsync(scheme);
        context.HttpContext.User = authentication.Principal ?? new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity());

        if (!HttpMethods.IsGet(context.HttpContext.Request.Method) && !HttpMethods.IsHead(context.HttpContext.Request.Method))
        {
            try
            {
                await context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context.HttpContext);
            }
            catch (AntiforgeryValidationException)
            {
                return Result<bool>.Failure(HttpStatusCode.BadRequest, "CSRF_INVALID");
            }
        }

        context.HttpContext.Response.Headers.CacheControl = "no-store";
        return await next(context);
    }
}
