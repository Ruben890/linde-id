using Commons.Infrastructure.Messaging.Persistence.Enums;
namespace Commons.Infrastructure.Messaging.Persistence.Entities;

public sealed class OutboxRow
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid VerificationId { get; set; }
    public string Topic { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public DeliveryStatus Status { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset AvailableAt { get; set; }
    public Guid? LeaseId { get; set; }
    public DateTimeOffset? LeaseUntil { get; set; }
}
