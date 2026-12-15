using Commons.Contracts.Documents.Enums;
using System.Text.Json;
using Verification.Application.Configuration.Options;
using Verification.Application.Constants.Events;
using Verification.Application.DTOs.Events;
using Verification.Application.Exceptions.Storage;
using Verification.Application.Interfaces.Events;
using Verification.Application.Interfaces.Persistence;
using Verification.Application.Interfaces.Repositories;
using Verification.Application.Services.Cryptography;
using Verification.Domain.Enums;
using Verification.Domain.Enums.Captures;
using Verification.Domain.ValueObjects;
using Verification.Domain.Enums.Scanner;
using Verification.Application.Interfaces.Scanner;
namespace Verification.Application.Services.Captures;

public sealed class CaptureProcessingService(ICaptureRepository captures, IVerificationSessionRepository sessions,
    ISessionOperationStore operations, IProgressWriter progress, CapturePolicy policy, TimeProvider clock, IScannerGrantRepository grants)
{
    public async Task HandleAsync(CaptureEvent message, CancellationToken cancellationToken)
    {
        if (message.OccurredAt == default || message.EventId == Guid.Empty || message.TenantId == Guid.Empty || message.VerificationId == Guid.Empty ||
            message.CorrelationId == Guid.Empty || message.CaptureId == Guid.Empty || message.BlobId == Guid.Empty ||
            message.AttemptNumber < 1 || !EventNames.IsSupported(message.EventType, message.SchemaVersion) ||
            (EventNames.IsQuality(message.EventType) && (message.Reason is null || !Enum.IsDefined(message.Reason.Value))))
        {
            throw new ArgumentException("Invalid event envelope.");
        }
        var fingerprint = SessionFingerprint.Hash(JsonSerializer.Serialize(message));
        await operations.BeginAsync(message.TenantId, $"event:{message.EventId:N}", cancellationToken);
        if (await progress.SeenAsync(message.EventId, message.TenantId, fingerprint, cancellationToken))
        {
            return;
        }
        await operations.LockSessionAsync(message.TenantId, message.VerificationId, cancellationToken);
        var session = await sessions.FindAsync(new TenantId(message.TenantId), new VerificationId(message.VerificationId), cancellationToken);
        var capture = await captures.FindAsync(message.TenantId, message.CaptureId, cancellationToken);
        if (session is null || capture is null || capture.VerificationId != message.VerificationId || capture.BlobId != message.BlobId)
        {
            throw new ArgumentException("Event does not match an allocation.");
        }
        var now = clock.GetUtcNow();
        if (capture.AttemptNumber == message.AttemptNumber && session.CurrentAttempt == message.AttemptNumber &&
            session.IsActive && session.Status != SessionStatus.DOCUMENT_RETRY_REQUIRED && session.ExpiresAt > now && capture.Status != CaptureStatus.SUPERSEDED)
        {
            if (capture.Status == CaptureStatus.AUTHORIZED)
            {
                throw new IncompleteUploadException();
            }
            if (EventNames.IsUploaded(message.EventType) && capture.Status == CaptureStatus.UPLOADED)
            {
                capture.StartProcessing();
                var stage = capture.Side switch
                {
                    CaptureSide.FRONT => SessionStatus.FRONT_PROCESSING,
                    CaptureSide.BACK => SessionStatus.BACK_PROCESSING,
                    CaptureSide.FACE => SessionStatus.FACE_PROCESSING,
                    _ => throw new ArgumentOutOfRangeException(nameof(message))
                };
                session.SetCaptureStage(stage, now);
                progress.Append(session, message.CorrelationId, EventNames.Processing, capture);
            }
            else if (EventNames.IsQuality(message.EventType) && capture.Status is CaptureStatus.UPLOADED or CaptureStatus.PROCESSING)
            {
                capture.ApplyQuality(message.Reason!.Value);
                var action = CaptureAction.NONE;
                if (capture.Status == CaptureStatus.RECAPTURE_REQUIRED)
                {
                    action = capture.Side switch
                    {
                        CaptureSide.FRONT => CaptureAction.RECAPTURE_FRONT,
                        CaptureSide.BACK => CaptureAction.RECAPTURE_BACK,
                        CaptureSide.FACE => CaptureAction.RECAPTURE_FACE,
                        _ => throw new ArgumentOutOfRangeException(nameof(message))
                    };
                    var current = await captures.CurrentAsync(message.TenantId, message.VerificationId, message.AttemptNumber, cancellationToken);
                    var bothFailed = current.Any(value => value.Side == CaptureSide.FRONT && value.Status == CaptureStatus.RECAPTURE_REQUIRED) &&
                        current.Any(value => value.Side == CaptureSide.BACK && value.Status == CaptureStatus.RECAPTURE_REQUIRED);
                    if (bothFailed && session.CurrentAttempt < policy.MaximumAttempts)
                    {
                        session.RestartCapture(now);
                        action = CaptureAction.RESTART;
                    }
                    else if (bothFailed || capture.Revision >= policy.MaximumRevisions)
                    {
                        session.SetCaptureStage(SessionStatus.REVIEW_REQUIRED, now);
                        action = CaptureAction.REVIEW_REQUIRED;
                    }
                    else
                    {
                        session.SetCaptureStage(capture.Side switch
                        {
                            CaptureSide.FRONT => SessionStatus.FRONT_PENDING,
                            CaptureSide.BACK => SessionStatus.BACK_PENDING,
                            _ => SessionStatus.FACE_PENDING
                        }, now);
                    }
                }
                else
                {
                    // Quality approval does not confirm document identity or issuer authenticity.
                    var profile = session.DocumentProfile ?? await grants.FindDocumentProfileAsync(message.TenantId, message.VerificationId, cancellationToken);
                    var stage = SessionStatus.DOCUMENT_VALIDATING;
                    if (profile != ScannerDocumentProfile.PASSPORT)
                    {
                        var current = await captures.CurrentAsync(message.TenantId, message.VerificationId, message.AttemptNumber, cancellationToken);
                        if (!current.Any(value => value.Side == CaptureSide.FRONT && value.Status == CaptureStatus.ACCEPTED))
                        {
                            stage = SessionStatus.FRONT_PENDING;
                        }
                        else if (!current.Any(value => value.Side == CaptureSide.BACK && value.Status == CaptureStatus.ACCEPTED))
                        {
                            stage = SessionStatus.BACK_PENDING;
                        }
                    }
                    session.SetCaptureStage(stage, now);
                }
                DocumentFailureReason? failure = message.Reason switch
                {
                    QualityReason.IMAGE_BLUR => DocumentFailureReason.IMAGE_BLUR,
                    QualityReason.IMAGE_GLARE => DocumentFailureReason.IMAGE_GLARE,
                    QualityReason.DOCUMENT_CROPPED => DocumentFailureReason.DOCUMENT_CROPPED,
                    _ => null
                };
                progress.Append(session, message.CorrelationId,
                    action == CaptureAction.NONE ? EventNames.Processing : EventNames.ActionRequired, capture, action, failure);
            }
        }
        progress.Acknowledge(message.EventId, message.TenantId, fingerprint);
        await operations.CommitAsync(cancellationToken);
    }
}
