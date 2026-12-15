using Commons.Application.Interfaces.Results;
using Commons.Presentation.Mapping.Results;
using Microsoft.AspNetCore.Http;

namespace Commons.Presentation.Filters.Results;

public sealed class ResultEndpointFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var response = await next(context);
        if (response is IResultContract result)
        {
            return ResultHttpMapper.Map(result, context.HttpContext);
        }

        return response;
    }
}
