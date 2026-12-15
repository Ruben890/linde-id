using System.Diagnostics;
using Commons.Infrastructure.Observability.Diagnostics;

namespace LindeId.Api.Middleware.Telemetry;

public sealed class RequestTelemetryMiddleware(RequestDelegate next, ILoggerFactory loggerFactory)
{
    private readonly ILogger operations = loggerFactory.CreateLogger(PlatformDiagnostics.SourceName);

    public async Task InvokeAsync(HttpContext context)
    {
        ActivityContext.TryParse(context.Request.Headers["traceparent"].ToString(), null, isRemote: true, out var parent);
        using var activity = PlatformDiagnostics.Activities.StartActivity("api.request", ActivityKind.Server, parent);
        var started = Stopwatch.GetTimestamp();
        var completed = false;
        try
        {
            await next(context);
            completed = context.Response.StatusCode < 500;
        }
        finally
        {
            // Only route templates are observable; URLs, values, headers and exceptions are excluded.
            var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
            activity?.SetTag("http.route", route ?? "unmatched");
            activity?.SetTag("http.response.status_code", context.Response.StatusCode);
            if (Guid.TryParse(context.Request.RouteValues["verificationId"]?.ToString(), out var verificationId))
            {
                activity?.SetTag("verification.id", verificationId.ToString("D"));
            }
            activity?.SetStatus(completed ? ActivityStatusCode.Ok : ActivityStatusCode.Error);
            operations.LogInformation("operation.completed {verification.id} {http.response.status_code}",
                activity?.GetTagItem("verification.id"), context.Response.StatusCode);
            PlatformDiagnostics.Record("api.request", started, completed);
        }
    }
}
