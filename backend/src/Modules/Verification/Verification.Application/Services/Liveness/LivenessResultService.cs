using Commons.Application.DTOs.Results;
using Commons.Contracts.Documents.Enums;
using Commons.Contracts.Sessions.Responses;
using FluentValidation;
using Verification.Application.Configuration.Options;
using Verification.Application.Constants.Events;
using Verification.Application.DTOs.Liveness;
using Verification.Application.Enums;
using Verification.Application.Interfaces.Events;
using Verification.Application.Interfaces.Persistence;
using Verification.Application.Interfaces.Repositories;
using Verification.Application.Services.Results;
using Verification.Domain.Entities;
using Verification.Domain.Enums;
using Verification.Domain.ValueObjects;

namespace Verification.Application.Services.Liveness;

public sealed class LivenessResultService(IVerificationSessionRepository sessions, VerifiedDocumentCaptureReader documents,
    ISessionOperationStore operations, IProgressWriter progress, CapturePolicy policy, TimeProvider clock,
    IValidator<ConfirmLiveness> validator)
{
    public Task<Result<SessionSnapshot>> ConfirmAsync(ConfirmLiveness request, Guid correlationId, CancellationToken token) =>
        ConfirmCoreAsync(request, correlationId, null, token);

    public Task<Result<SessionSnapshot>> ConfirmChallengeAsync(BoundLivenessChallenge challenge, bool passed,
        Guid correlationId, CancellationToken token) =>
        ConfirmCoreAsync(new ConfirmLiveness(challenge.TenantId, challenge.VerificationId, challenge.AttemptNumber, passed),
            correlationId, challenge.FrontCaptureId, token);

    private async Task<Result<SessionSnapshot>> ConfirmCoreAsync(ConfirmLiveness request, Guid correlationId,
        Guid? expectedFrontId, CancellationToken token)
    {
        await validator.ValidateAndThrowAsync(request, token);
        await operations.BeginAsync(request.TenantId, $"session:{request.VerificationId:N}", token);
        var session = await sessions.FindAsync(new TenantId(request.TenantId), new VerificationId(request.VerificationId), token);
        if (session is null || session.CurrentAttempt != request.AttemptNumber)
        {
            await operations.RollbackAsync(token);
            return SessionResults.Failure(session is null ? SessionError.SESSION_NOT_FOUND : SessionError.VERSION_CONFLICT);
        }

        var passed = request.Passed == true;
        if ((passed && session.Status == SessionStatus.COMPLETED) ||
            (!passed && session.Status is SessionStatus.DOCUMENT_RETRY_REQUIRED or SessionStatus.REJECTED))
        {
            await operations.CommitAsync(token);
            return Snapshot(session);
        }

        var now = clock.GetUtcNow();
        if (!session.IsActive || session.ExpiresAt <= now ||
            session.Status is not (SessionStatus.DOCUMENT_VALIDATING or SessionStatus.FACE_PENDING or SessionStatus.FACE_PROCESSING))
        {
            await operations.RollbackAsync(token);
            return SessionResults.Failure(SessionError.SESSION_TERMINAL);
        }

        var front = await documents.FindFrontAsync(session, token);
        if (front is null || expectedFrontId.HasValue && front.Id != expectedFrontId.Value)
        {
            await operations.RollbackAsync(token);
            return SessionResults.Failure(SessionError.SESSION_TERMINAL);
        }

        if (passed)
        {
            session.CompleteAfterLiveness(now);
        }
        else
        {
            session.RejectDocumentAttempt(now, policy.MaximumAttempts);
            if (expectedFrontId.HasValue)
            {
                progress.Append(session, correlationId, EventNames.FaceRejected, reason: DocumentFailureReason.FACE_MISMATCH);
            }
        }
        progress.Append(session, correlationId, EventNames.DocumentAttemptClosed);
        await operations.CommitAsync(token);
        return Snapshot(session);
    }

    private static Result<SessionSnapshot> Snapshot(VerificationSession session) =>
        Result<SessionSnapshot>.Success(new SessionSnapshot(session.TenantId.Value, session.Id.Value,
            session.Status.ToString(), session.CurrentAttempt, session.Version, session.CreatedAt, session.ExpiresAt));
}
