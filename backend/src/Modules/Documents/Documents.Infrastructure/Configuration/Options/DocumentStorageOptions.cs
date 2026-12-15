namespace Documents.Infrastructure.Configuration.Options;

public sealed class DocumentStorageOptions
{
    public string Container { get; set; } = "captures";
    public string KafkaBootstrapServers { get; set; } = string.Empty;
    public bool LocalEmulator { get; set; }
    public string EmulatorHost { get; set; } = string.Empty;
    public int StorageNetworkTimeoutSeconds { get; set; } = 5;
    public int StorageRetryAttempts { get; set; } = 2;
}
