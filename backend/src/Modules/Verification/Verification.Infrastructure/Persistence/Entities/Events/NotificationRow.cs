using Commons.Infrastructure.Messaging.Persistence.Enums;
namespace Verification.Infrastructure.Persistence.Entities.Events;

public sealed class NotificationRow
{
    public Guid Id { get; set; }
    public Guid BlobId { get; set; }
    public DeliveryStatus Status { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset AvailableAt { get; set; }
    public Guid? LeaseId { get; set; }
    public DateTimeOffset? LeaseUntil { get; set; }
}
