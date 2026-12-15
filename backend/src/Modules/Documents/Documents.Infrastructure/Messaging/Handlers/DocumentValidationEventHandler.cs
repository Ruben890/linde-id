using Commons.Application.DTOs.Messaging;
using Commons.Application.Interfaces.Messaging;
using Documents.Application.DTOs.Events;
using Documents.Application.Interfaces;
using Commons.Infrastructure.Messaging.Persistence.Services;
using Documents.Infrastructure.Persistence.Contexts;
using System.Text.Json;

namespace Documents.Infrastructure.Messaging.Handlers;

public sealed class DocumentValidationEventHandler(IDocumentProcessingRepository processor, RejectedEventStore<DocumentDbContext> rejected) : IEventHandler<DocumentWorkItem>
{
    public Task HandleAsync(DocumentWorkItem message, EventPosition position, CancellationToken cancellationToken)
    {
        if (message.EventType != position.Topic || position.Key != $"{message.TenantId:N}:{message.VerificationId:N}")
        {
            throw new JsonException();
        }
        return processor.ValidateAsync(message, cancellationToken);
    }

    public Task RejectAsync(EventPosition position, CancellationToken cancellationToken) => rejected.RecordAsync(position, cancellationToken);
}
