namespace Administration.Infrastructure.Persistence.Entities;
public sealed class AdminOperation
{
    public Guid ActorId { get; set; }
    public string KeyHash { get; set; } = string.Empty;
    public string RequestHash { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string ResponseJson { get; set; } = string.Empty;
    public Guid CorrelationId { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
}
