using OpenTelemetry.Logs;
using Microsoft.Extensions.Logging;
using Commons.Infrastructure.Observability.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Commons.Infrastructure.Observability.Configuration;

public static class TelemetryRegistration
{
    public static IServiceCollection AddPlatformTelemetry(this IServiceCollection services, IConfiguration configuration, string serviceName)
    {
        var options = configuration.GetSection(TelemetryOptions.SectionName).Get<TelemetryOptions>() ?? new();
        Uri? endpoint = null;
        if (!string.IsNullOrWhiteSpace(options.Endpoint) &&
            (!Uri.TryCreate(options.Endpoint, UriKind.Absolute, out endpoint) ||
            endpoint.UserInfo.Length != 0 || endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0 ||
            endpoint.AbsolutePath != "/" ||
            (endpoint.Scheme != Uri.UriSchemeHttps && !(endpoint.Scheme == Uri.UriSchemeHttp && (endpoint.IsLoopback || options.AllowInsecureTransport)))))
        {
            throw new InvalidOperationException("Invalid telemetry endpoint.");
        }
        if (options.ExportTimeoutMilliseconds is < 100 or > 30000 || options.MaximumQueueSize is < 1 or > 65536 ||
            options.MaximumBatchSize < 1 || options.MaximumBatchSize > options.MaximumQueueSize || !double.IsFinite(options.SamplingRatio) || options.SamplingRatio is < 0 or > 1)
        {
            throw new InvalidOperationException("Invalid telemetry endpoint or sampling ratio.");
        }

        services.AddLogging(logging =>
        {
            logging.AddFilter<OpenTelemetryLoggerProvider>((category, level) => category == PlatformDiagnostics.SourceName && level >= LogLevel.Information);
            logging.AddOpenTelemetry(logs =>
            {
                logs.SetResourceBuilder(ResourceBuilder.CreateEmpty().AddService(serviceName));
                logs.IncludeScopes = false;
                logs.IncludeFormattedMessage = false;
                if (endpoint is null)
                {
                    return;
                }
                logs.AddOtlpExporter(exporter =>
                {
                    exporter.Endpoint = endpoint;
                    exporter.Protocol = OtlpExportProtocol.Grpc;
                    exporter.TimeoutMilliseconds = options.ExportTimeoutMilliseconds;
                    exporter.BatchExportProcessorOptions.MaxQueueSize = options.MaximumQueueSize;
                    exporter.BatchExportProcessorOptions.MaxExportBatchSize = options.MaximumBatchSize;
                });
            });
        });
        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.Clear().AddService(serviceName))
            .WithTracing(traces =>
            {
                traces.AddSource(PlatformDiagnostics.SourceName, "LindeId.Messaging")
                .SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(options.SamplingRatio),
                    localParentNotSampled: new TraceIdRatioBasedSampler(options.SamplingRatio)));
                if (endpoint is null)
                {
                    return;
                }
                traces.AddOtlpExporter(exporter =>
                {
                    exporter.Endpoint = endpoint;
                    exporter.Protocol = OtlpExportProtocol.Grpc;
                    exporter.TimeoutMilliseconds = options.ExportTimeoutMilliseconds;
                    exporter.BatchExportProcessorOptions.MaxQueueSize = options.MaximumQueueSize;
                    exporter.BatchExportProcessorOptions.MaxExportBatchSize = options.MaximumBatchSize;
                });
            })
            .WithMetrics(metrics =>
            {
                metrics.AddMeter(PlatformDiagnostics.SourceName);
                if (endpoint is null)
                {
                    return;
                }
                metrics.AddOtlpExporter(exporter =>
                {
                    exporter.Endpoint = endpoint;
                    exporter.Protocol = OtlpExportProtocol.Grpc;
                    exporter.TimeoutMilliseconds = options.ExportTimeoutMilliseconds;
                });
            });
        return services;
    }
}
