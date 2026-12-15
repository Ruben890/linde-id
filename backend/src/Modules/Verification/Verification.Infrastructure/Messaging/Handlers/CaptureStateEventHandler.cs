using Commons.Application.DTOs.Messaging;
using Commons.Application.Interfaces.Messaging;
using Verification.Application.DTOs.Events;
using Verification.Application.Services.Captures;
using Commons.Infrastructure.Messaging.Persistence.Services;
using Verification.Infrastructure.Persistence.Contexts;
using Verification.Infrastructure.Messaging.Validation;

namespace Verification.Infrastructure.Messaging.Handlers;

public sealed class CaptureStateEventHandler(CaptureProcessingService processor, RejectedEventStore<VerificationDbContext> rejected) : IEventHandler<CaptureEvent>
{
    public Task HandleAsync(CaptureEvent message, EventPosition position, CancellationToken cancellationToken)
    {
        CaptureEventEnvelope.Validate(message, position);
        return processor.HandleAsync(message, cancellationToken);
    }

    public Task RejectAsync(EventPosition position, CancellationToken cancellationToken) => rejected.RecordAsync(position, cancellationToken);
}
