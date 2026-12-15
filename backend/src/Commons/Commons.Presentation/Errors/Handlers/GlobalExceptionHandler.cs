using Commons.Presentation.Mapping.Exceptions;
using Commons.Contracts.Http;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Commons.Presentation.Errors.Handlers;

// Fallback for failures before endpoint filters (binding, authentication and middleware).
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            return true;
        }

        var result = ExceptionProblemMapper.Map(exception, context);
        logger.LogWarning("Handled request failure: status {StatusCode}, correlation {CorrelationId}",
            ((IStatusCodeHttpResult)result).StatusCode, context.Items[ApiProtocol.CorrelationItem]);
        await result.ExecuteAsync(context);
        return true;
    }
}
