namespace Verification.Infrastructure.Configuration.Options;

public sealed class CaptureProcessingOptions
{
    public const string SectionName = "Captures";
    public string Container { get; set; } = "captures";
    public string KafkaBootstrapServers { get; set; } = "127.0.0.1:9092";
    public string ConsumerGroup { get; set; } = "identity-orchestrator-v1";
    public string QualityConsumerGroup { get; set; } = "identity-quality-v1";
    public string WebhookKey { get; set; } = string.Empty;
    public bool LocalEmulator { get; set; }
    public string EmulatorHost { get; set; } = string.Empty;
    public int StorageNetworkTimeoutSeconds { get; set; } = 5;
    public int StorageRetryAttempts { get; set; } = 2;
    public int NotificationTimeoutSeconds { get; set; } = 30;
}
