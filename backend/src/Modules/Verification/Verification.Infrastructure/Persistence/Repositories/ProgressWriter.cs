using Commons.Contracts.Documents.Enums;
using Commons.Infrastructure.Messaging.Persistence.Entities;
using Verification.Infrastructure.Messaging.Serialization;
using Microsoft.EntityFrameworkCore;
using Verification.Application.Constants.Events;
using Verification.Application.DTOs.Auditing;
using Verification.Application.DTOs.Events;
using Verification.Application.Interfaces.Events;
using Verification.Domain.Entities;
using Verification.Domain.Entities.Captures;
using Verification.Domain.Enums.Captures;
using Verification.Infrastructure.Persistence.Contexts;
using Verification.Infrastructure.Persistence.Entities.Events;
namespace Verification.Infrastructure.Persistence.Repositories;

public sealed class ProgressWriter(VerificationDbContext database, TimeProvider clock) : IProgressWriter
{
    public void Audit(SessionAudit audit)
    {
        database.Set<SessionEventRow>().Add(new SessionEventRow
        {
            TenantId = audit.TenantId,
            VerificationId = audit.VerificationId,
            CorrelationId = audit.CorrelationId,
            Version = audit.Version,
            EventType = EventNames.StateChanged,
            AttemptNumber = database.ChangeTracker.Entries<VerificationSession>()
                .Where(entry => entry.Entity.TenantId.Value == audit.TenantId && entry.Entity.Id.Value == audit.VerificationId)
                .Select(entry => entry.Entity.CurrentAttempt).SingleOrDefault(1)
        });
    }

    public void Append(VerificationSession session, Guid correlationId, string eventType, Capture? capture = null, CaptureAction action = CaptureAction.NONE, DocumentFailureReason? reason = null)
    {
        database.Set<SessionEventRow>().Add(new SessionEventRow
        {
            TenantId = session.TenantId.Value,
            VerificationId = session.Id.Value,
            CorrelationId = correlationId,
            EventType = eventType,
            Version = session.Version,
            AttemptNumber = session.CurrentAttempt,
            CaptureId = capture?.Id,
            Side = capture?.Side,
            Action = action,
            Reason = reason
        });
    }

    public Task<bool> HasCaptureEventAsync(Guid tenantId, Guid captureId, string eventType, CancellationToken cancellationToken) =>
        database.Set<SessionEventRow>().AnyAsync(row => row.TenantId == tenantId && row.CaptureId == captureId && row.EventType == eventType, cancellationToken);

    public void Uploaded(Capture capture)
    {
        var message = new CaptureEvent(Guid.NewGuid(), capture.TenantId, capture.VerificationId,
            capture.CorrelationId, EventNames.SchemaVersion, EventNames.Uploaded, clock.GetUtcNow(), capture.Id,
            capture.AttemptNumber, capture.BlobId);
        database.Set<OutboxRow>().Add(new OutboxRow
        {
            Id = message.EventId,
            TenantId = capture.TenantId,
            VerificationId = capture.VerificationId,
            Topic = EventNames.Uploaded,
            Payload = CaptureEventCodec.Serialize(message),
            AvailableAt = clock.GetUtcNow()
        });
    }

    public async Task<bool> SeenAsync(Guid eventId, Guid tenantId, string fingerprint, CancellationToken cancellationToken)
    {
        var stored = await database.Set<InboxRow>().AsNoTracking().SingleOrDefaultAsync(row => row.EventId == eventId && row.TenantId == tenantId, cancellationToken);
        if (stored is not null && stored.Fingerprint != fingerprint)
        {
            throw new ArgumentException("Event identity was reused with different content.");
        }
        return stored is not null;
    }

    public void Acknowledge(Guid eventId, Guid tenantId, string fingerprint) =>
        database.Set<InboxRow>().Add(new InboxRow { EventId = eventId, TenantId = tenantId, Fingerprint = fingerprint });
}
