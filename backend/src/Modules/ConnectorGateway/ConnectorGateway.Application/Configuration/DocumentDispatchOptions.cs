namespace ConnectorGateway.Application.Configuration;

public sealed class DocumentDispatchOptions
{
    public string WorkerKeySha256 { get; set; } = string.Empty;
    public int Capacity { get; set; } = 32;
    public int Concurrency { get; set; } = 4;
    public int ReceiptCapacity { get; set; } = 512;
    public int ReceiptMinutes { get; set; } = 5;
    public int IngressConcurrency { get; set; } = 8;
    public int IngressTimeoutSeconds { get; set; } = 5;
    public int SubscriptionCapacity { get; set; } = 256;
    public int OutcomeCapacity { get; set; } = 512;
    public int DeliveryConcurrency { get; set; } = 64;
    public int SubscriptionSeconds { get; set; } = 60;
    public int OutcomeMinutes { get; set; } = 5;
    public int DeliveryTimeoutSeconds { get; set; } = 30;
    public int AcknowledgementTimeoutSeconds { get; set; } = 10;
    public int SubscriptionQueueCapacity { get; set; } = 8;
    public int RetryAttempts { get; set; } = 2;
    public int RetryDelayMilliseconds { get; set; } = 1000;
    public int RetryMaximumDelayMilliseconds { get; set; } = 5000;
    public int CircuitMinimumThroughput { get; set; } = 4;
    public int CircuitSamplingSeconds { get; set; } = 30;
    public int CircuitBreakSeconds { get; set; } = 15;
    public double CircuitFailureRatio { get; set; } = 0.5;
}
