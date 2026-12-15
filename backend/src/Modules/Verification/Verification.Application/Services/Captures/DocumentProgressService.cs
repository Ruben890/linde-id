using Commons.Contracts.Documents.Events;
using Verification.Application.Configuration.Options;
using Verification.Domain.Enums;
using Commons.Contracts.Documents.Interfaces;
using Verification.Application.Constants.Events;
using Verification.Application.Interfaces.Events;
using Verification.Application.Interfaces.Persistence;
using Verification.Application.Interfaces.Repositories;
using Verification.Domain.Enums.Captures;
using Verification.Domain.ValueObjects;

namespace Verification.Application.Services.Captures;

public sealed class DocumentProgressService(IVerificationSessionRepository sessions, ICaptureRepository captures,
    ISessionOperationStore operations, IProgressWriter progress, TimeProvider clock, CapturePolicy? policy = null) : IDocumentProgressSink
{
    public async Task ReportAsync(DocumentProgressUpdate update, CancellationToken cancellationToken)
    {
        var eventType = DocumentProgressEvents.Name(update.Stage);
        await operations.BeginAsync(update.TenantId, $"document-progress:{update.CaptureId:N}", cancellationToken);
        await operations.LockSessionAsync(update.TenantId, update.VerificationId, cancellationToken);
        var session = await sessions.FindAsync(new TenantId(update.TenantId), new VerificationId(update.VerificationId), cancellationToken);
        var capture = await captures.FindAsync(update.TenantId, update.CaptureId, cancellationToken);
        if (session is null || capture is null || !session.IsActive || session.ExpiresAt <= clock.GetUtcNow() ||
            session.Status == SessionStatus.DOCUMENT_RETRY_REQUIRED || session.CurrentAttempt != update.AttemptNumber || capture.AttemptNumber != update.AttemptNumber ||
            capture.VerificationId != update.VerificationId || capture.CorrelationId != update.CorrelationId ||
            capture.Status is not (CaptureStatus.UPLOADED or CaptureStatus.PROCESSING or CaptureStatus.ACCEPTED))
        {
            await operations.RollbackAsync(cancellationToken);
            return;
        }
        var rejected = update.Stage == DocumentProgressStage.CompanyRejected ||
            (update.Stage == DocumentProgressStage.CompanyUnavailable && update.Reason.HasValue);
        if (rejected)
        {
            session.RejectDocumentAttempt(clock.GetUtcNow(), policy?.MaximumAttempts ?? 3);
        }
        if (!await progress.HasCaptureEventAsync(update.TenantId, update.CaptureId, eventType, cancellationToken))
        {
            progress.Append(session, update.CorrelationId, eventType, capture, reason: update.Reason);
        }
        if (rejected)
        {
            progress.Append(session, update.CorrelationId, EventNames.DocumentAttemptClosed);
        }
        await operations.CommitAsync(cancellationToken);
    }
}
