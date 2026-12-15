namespace Documents.Infrastructure.Configuration.Options;

public sealed class DocumentProcessingOptions
{
    public const string SectionName = "Documents";
    public string AwsRegion { get; set; } = "us-east-1";
    public int OcrTimeoutSeconds { get; set; } = 20;
    public int GatewayRequestTimeoutSeconds { get; set; } = 5;
    public int ObservationTimeoutSeconds { get; set; } = 45;
    public int ObservationPollMilliseconds { get; set; } = 300;
    public int ObservationRetryAttempts { get; set; } = 2;
    public int ObservationRetryDelayMilliseconds { get; set; } = 300;
    public int ProcessingLeaseSeconds { get; set; } = 120;
    public int MaximumImageBytes { get; set; } = 10485760;
    public string ConsumerGroup { get; set; } = "identity-documents-v1";
    public string ValidationConsumerGroup { get; set; } = "identity-validation-v1";
    public string GatewayUrl { get; set; } = string.Empty;
    public string WorkerKey { get; set; } = string.Empty;
    public bool AllowLoopbackHttp { get; set; }
}
