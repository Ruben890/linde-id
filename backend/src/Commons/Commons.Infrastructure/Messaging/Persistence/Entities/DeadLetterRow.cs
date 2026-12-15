namespace Commons.Infrastructure.Messaging.Persistence.Entities;

public sealed class DeadLetterRow
{
    public Guid Id { get; set; }
    public string Topic { get; set; } = string.Empty;
    public int Partition { get; set; }
    public long Offset { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
}
