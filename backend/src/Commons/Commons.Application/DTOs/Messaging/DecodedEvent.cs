namespace Commons.Application.DTOs.Messaging;

public sealed record DecodedEvent<TMessage>(TMessage Message, Guid EventId, Guid CorrelationId, string? TraceParent = null, Guid? VerificationId = null);
