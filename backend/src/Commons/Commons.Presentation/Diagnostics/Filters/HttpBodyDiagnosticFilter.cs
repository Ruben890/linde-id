using Commons.Presentation.Diagnostics.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;

namespace Commons.Presentation.Diagnostics.Filters;

public sealed class HttpBodyDiagnosticFilter(IHttpBodyDiagnostics diagnostics) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var response = await next(context);
        var bodyType = context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<IAcceptsMetadata>()?.RequestType;
        var request = bodyType is null ? null : context.Arguments.FirstOrDefault(value => value?.GetType() == bodyType);
        diagnostics.Record(context.HttpContext, request, (response as IValueHttpResult)?.Value ?? "***",
            (response as IStatusCodeHttpResult)?.StatusCode ?? context.HttpContext.Response.StatusCode);
        return response;
    }
}
