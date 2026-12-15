using Commons.Contracts.Documents.Enums;
using Verification.Domain.Entities;
using Verification.Domain.Entities.Captures;
using Verification.Domain.Enums.Captures;
using Verification.Application.DTOs.Auditing;
namespace Verification.Application.Interfaces.Events;

public interface IProgressWriter
{
    void Audit(SessionAudit audit);

    void Append(VerificationSession session, Guid correlationId, string eventType, Capture? capture = null, CaptureAction action = CaptureAction.NONE, DocumentFailureReason? reason = null);

    Task<bool> HasCaptureEventAsync(Guid tenantId, Guid captureId, string eventType, CancellationToken cancellationToken);

    void Uploaded(Capture capture);

    Task<bool> SeenAsync(Guid eventId, Guid tenantId, string fingerprint, CancellationToken cancellationToken);

    void Acknowledge(Guid eventId, Guid tenantId, string fingerprint);
}
