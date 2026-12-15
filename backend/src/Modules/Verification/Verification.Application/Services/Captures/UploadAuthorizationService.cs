using Verification.Application.Enums;
using System.Net;
using FluentValidation;
using Commons.Application.DTOs.Results;
using Verification.Application.Configuration.Options;
using Verification.Application.DTOs.Captures;
using Verification.Application.Interfaces.Events;
using Verification.Application.Interfaces.Persistence;
using Verification.Application.Interfaces.Repositories;
using Verification.Application.Interfaces.Storage;
using Verification.Application.Constants.Events;
using Verification.Application.Services.Cryptography;
using Verification.Domain.Entities.Captures;
using Verification.Domain.Enums;
using Verification.Domain.Enums.Captures;
using Verification.Domain.ValueObjects;
namespace Verification.Application.Services.Captures;

public sealed class UploadAuthorizationService(IVerificationSessionRepository sessions, ICaptureRepository captures,
    ISessionOperationStore operations, IProgressWriter progress, IBlobStorage storage, CapturePolicy policy,
    TimeProvider clock, IValidator<AuthorizeCaptureCommand> validator)
{
    public async Task<Result<UploadAuthorization>> AuthorizeAsync(AuthorizeCaptureCommand command, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(command, cancellationToken);
        var tenantId = command.Caller.TenantId;
        var keyHash = SessionFingerprint.Hash(command.IdempotencyKey);
        var fingerprint = SessionFingerprint.Hash(FormattableString.Invariant($"{command.VerificationId:N}|{command.Side}|{command.Length}|{command.Sha256.ToLowerInvariant()}|{command.ContentType}"));
        await operations.BeginAsync(tenantId, $"upload:{keyHash}", cancellationToken);
        await operations.LockSessionAsync(tenantId, command.VerificationId, cancellationToken);
        var session = await sessions.FindAsync(new TenantId(tenantId), new VerificationId(command.VerificationId), cancellationToken);
        if (session is null)
        {
            return Failure(HttpStatusCode.NotFound, CaptureError.SESSION_NOT_FOUND);
        }
        var now = clock.GetUtcNow();
        if (!session.IsActive || session.Status == SessionStatus.DOCUMENT_RETRY_REQUIRED || session.ExpiresAt <= now)
        {
            return Failure(HttpStatusCode.Gone, CaptureError.SESSION_TERMINAL);
        }
        if (session.DocumentNumberHash is null)
        {
            return Failure(HttpStatusCode.PreconditionRequired, CaptureError.DOCUMENT_NUMBER_REQUIRED);
        }
        var existing = await captures.FindByKeyAsync(tenantId, keyHash, cancellationToken);
        if (existing is not null)
        {
            if (existing.RequestHash != fingerprint)
            {
                return Failure(HttpStatusCode.Conflict, CaptureError.IDEMPOTENCY_CONFLICT);
            }
            if (existing.ExpiresAt <= now || existing.Status != CaptureStatus.AUTHORIZED || existing.AttemptNumber != session.CurrentAttempt)
            {
                return Failure(HttpStatusCode.Gone, CaptureError.UPLOAD_AUTHORIZATION_EXPIRED);
            }
            return Response(existing);
        }
        var current = await captures.CurrentAsync(tenantId, command.VerificationId, session.CurrentAttempt, cancellationToken);
        if (command.Side is CaptureSide.FRONT or CaptureSide.BACK && current.Any(capture =>
            capture.Side is CaptureSide.FRONT or CaptureSide.BACK && capture.Side != command.Side &&
            string.Equals(capture.Sha256, command.Sha256, StringComparison.OrdinalIgnoreCase)))
        {
            return Failure(HttpStatusCode.Conflict, CaptureError.CAPTURE_IMAGE_REUSED);
        }
        var previous = current.SingleOrDefault(capture => capture.Side == command.Side);
        if (previous is not null && previous.Status != CaptureStatus.RECAPTURE_REQUIRED &&
            !(previous.Status == CaptureStatus.AUTHORIZED && previous.ExpiresAt <= now))
        {
            return Failure(HttpStatusCode.Conflict, CaptureError.CAPTURE_ALREADY_ACTIVE);
        }
        var revision = (previous?.Revision ?? 0) + 1;
        if (revision > policy.MaximumRevisions)
        {
            return Failure(HttpStatusCode.Conflict, CaptureError.CAPTURE_LIMIT_REACHED);
        }
        var createdAt = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
        var expiresAt = createdAt.AddMinutes(policy.UploadMinutes);
        if (expiresAt > session.ExpiresAt)
        {
            expiresAt = session.ExpiresAt;
        }
        previous?.Supersede();
        var capture = Capture.Authorize(tenantId, command.VerificationId, command.Caller.CorrelationId, command.Side,
            session.CurrentAttempt, revision, command.Length, command.Sha256, command.ContentType, keyHash,
            fingerprint, createdAt, expiresAt);
        captures.Add(capture);
        session.SetCaptureStage(command.Side switch
        {
            CaptureSide.FRONT => SessionStatus.FRONT_PENDING,
            CaptureSide.BACK => SessionStatus.BACK_PENDING,
            CaptureSide.FACE => SessionStatus.FACE_PENDING,
            _ => throw new ArgumentOutOfRangeException(nameof(command))
        }, now);
        progress.Append(session, command.Caller.CorrelationId, EventNames.StateChanged, capture);
        var response = Response(capture);
        await operations.CommitAsync(cancellationToken);
        return response;
    }

    private Result<UploadAuthorization> Response(Capture capture) => Result<UploadAuthorization>.Success(
        new UploadAuthorization(capture.Id, capture.BlobId, capture.Side, capture.AttemptNumber, capture.Revision,
            capture.ExpiresAt, storage.Authorize(capture), "PUT", storage.UploadHeaders(capture)), HttpStatusCode.Created);

    private static Result<UploadAuthorization> Failure(HttpStatusCode status, CaptureError code) =>
        Result<UploadAuthorization>.Failure(status, code.ToString());
}
