using Commons.Application.DTOs.Messaging;
using Commons.Application.Interfaces.Messaging;
using Commons.Contracts.Documents.Events;
using Commons.Contracts.Documents.Interfaces;
using Commons.Infrastructure.Messaging.Persistence.Services;
using Verification.Infrastructure.Persistence.Contexts;

namespace Verification.Infrastructure.Messaging.Handlers;

public sealed class DocumentOutcomeEventHandler(IDocumentProgressSink progress,
    RejectedEventStore<VerificationDbContext> rejected) : IEventHandler<DocumentProgressUpdate>
{
    public Task HandleAsync(DocumentProgressUpdate message, EventPosition position, CancellationToken cancellationToken) =>
        progress.ReportAsync(message, cancellationToken);

    public Task RejectAsync(EventPosition position, CancellationToken cancellationToken) => rejected.RecordAsync(position, cancellationToken);
}
