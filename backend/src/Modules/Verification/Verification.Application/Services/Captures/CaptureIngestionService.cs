using Verification.Application.Interfaces.Repositories;
using Verification.Application.Interfaces.Persistence;
using Verification.Application.Interfaces.Events;
using Verification.Application.Interfaces.Storage;
using Verification.Application.Constants.Events;
using Verification.Domain.Enums.Captures;
using Verification.Domain.Enums;
using Verification.Domain.ValueObjects;
namespace Verification.Application.Services.Captures;

public sealed class CaptureIngestionService(ICaptureRepository captures, IVerificationSessionRepository sessions,
    ISessionOperationStore operations, IProgressWriter progress, IBlobStorage storage, TimeProvider clock)
{
    public async Task IngestAsync(Guid blobId, CancellationToken cancellationToken)
    {
        var capture = await captures.FindByBlobAsync(blobId, cancellationToken);
        if (capture is null || capture.Status != CaptureStatus.AUTHORIZED)
        {
            return;
        }
        await operations.BeginAsync(capture.TenantId, $"session:{capture.VerificationId:N}", cancellationToken);
        var session = await sessions.FindAsync(new TenantId(capture.TenantId), new VerificationId(capture.VerificationId), cancellationToken);
        // The repository refreshes tracked captures after the session lock to fence concurrent deliveries.
        capture = await captures.FindAsync(capture.TenantId, capture.Id, cancellationToken);
        if (capture is null || session is null || !session.IsActive || session.Status == SessionStatus.DOCUMENT_RETRY_REQUIRED || session.ExpiresAt <= clock.GetUtcNow() ||
            capture.AttemptNumber != session.CurrentAttempt || capture.Status != CaptureStatus.AUTHORIZED)
        {
            return;
        }
        // Serialize snapshot creation with attempt closure.
        var snapshot = await storage.VerifyAndSnapshotAsync(capture, cancellationToken);
        capture.Uploaded(snapshot);
        progress.Uploaded(capture);
        progress.Append(session, capture.CorrelationId, EventNames.Processing, capture);
        await operations.CommitAsync(cancellationToken);
    }
}
