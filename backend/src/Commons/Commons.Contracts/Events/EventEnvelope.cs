namespace Commons.Contracts.Events;

public sealed record EventEnvelope<TPayload>(Guid EventId, string EventType, string SchemaVersion,
    Guid TenantId, Guid? VerificationId, Guid CorrelationId, Guid? CausationId,
    DateTimeOffset OccurredAt, string Producer, TPayload Payload, string? TraceParent = null);
