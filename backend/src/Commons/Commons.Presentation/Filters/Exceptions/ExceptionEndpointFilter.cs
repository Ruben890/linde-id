using Commons.Presentation.Mapping.Exceptions;
using Commons.Contracts.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Commons.Presentation.Filters.Exceptions;

public sealed class ExceptionEndpointFilter(ILogger<ExceptionEndpointFilter> logger) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (OperationCanceledException) when (context.HttpContext.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            var result = ExceptionProblemMapper.Map(exception, context.HttpContext);
            logger.LogWarning("Handled request failure: status {StatusCode}, correlation {CorrelationId}",
                ((IStatusCodeHttpResult)result).StatusCode, context.HttpContext.Items[ApiProtocol.CorrelationItem]);
            return result;
        }
    }
}
