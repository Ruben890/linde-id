using LindeId.Api.Configuration.Options;
using Commons.Contracts.Http;
using Commons.Infrastructure.Observability.Diagnostics;
using Commons.Presentation.Diagnostics.Interfaces;
using Commons.Presentation.Diagnostics.Serialization;
using Microsoft.Extensions.Options;

namespace LindeId.Api.Middleware.Telemetry;

public sealed class HttpBodyDiagnostics(IOptions<HttpBodyDiagnosticOptions> options, IHostEnvironment environment,
    ILoggerFactory loggers) : IHttpBodyDiagnostics
{
    private readonly ILogger logger = loggers.CreateLogger(PlatformDiagnostics.SourceName);

    public void Record(HttpContext context, object? request, object? response, int statusCode)
    {
        if (!environment.IsDevelopment() || !options.Value.Enabled)
        {
            return;
        }
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        var correlation = context.Items[ApiProtocol.CorrelationItem] as Guid?;
        logger.LogInformation("http.diagnostic {http.route} {http.request.body.redacted} {http.response.body.redacted} {http.response.status_code} {correlation.id}",
            route, HttpBodyProjection.Create(request, options.Value.MaximumBodyBytes),
            HttpBodyProjection.Create(response, options.Value.MaximumBodyBytes), statusCode, correlation?.ToString("D"));
    }
}
