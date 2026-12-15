namespace Commons.Infrastructure.Observability.Configuration;

public sealed class TelemetryOptions
{
    public const string SectionName = "Telemetry";
    public string Endpoint { get; set; } = string.Empty;
    public bool AllowInsecureTransport { get; set; }
    public double SamplingRatio { get; set; } = 1;
    public int ExportTimeoutMilliseconds { get; set; } = 3000;
    public int MaximumQueueSize { get; set; } = 512;
    public int MaximumBatchSize { get; set; } = 64;
}
