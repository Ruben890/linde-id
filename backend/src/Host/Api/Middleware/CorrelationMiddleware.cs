using Commons.Contracts.Http;
using Commons.Presentation.Mapping.Results;

namespace LindeId.Api.Middleware;

internal sealed class CorrelationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = Guid.NewGuid();
        var header = context.Request.Headers[ApiProtocol.CorrelationHeader].ToString();
        var valid = header.Length == 0 || (Guid.TryParse(header, out correlationId) && correlationId != Guid.Empty);
        if (!valid)
        {
            correlationId = Guid.NewGuid();
        }

        context.Items[ApiProtocol.CorrelationItem] = correlationId;
        context.Response.Headers[ApiProtocol.CorrelationHeader] = correlationId.ToString();
        if (!valid)
        {
            await ResultHttpMapper.Problem(context, 400, ApiErrorCode.INVALID_CORRELATION_ID.ToString()).ExecuteAsync(context);
            return;
        }

        await next(context);
    }
}
