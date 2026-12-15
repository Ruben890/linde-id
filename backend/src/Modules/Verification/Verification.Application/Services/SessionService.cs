using FluentValidation;
using Verification.Application.Configuration.Options;
using Verification.Application.Constants.Events;
using Verification.Application.Interfaces.Events;
using Verification.Application.DTOs.Commands;
using Verification.Application.DTOs.Queries;
using System.Net;
using Verification.Application.DTOs.Requests;
using Verification.Application.Services.Results;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Sessions.Responses;
using Verification.Application.DTOs.Auditing;
using Verification.Application.DTOs.Operations;
using Verification.Application.Enums;
using Verification.Application.Interfaces.Persistence;
using Verification.Application.Interfaces.Repositories;
using Verification.Application.Services.Cryptography;
using Verification.Domain.Entities;
using Verification.Domain.Enums;
using Verification.Domain.ValueObjects;

namespace Verification.Application.Services;

public sealed class SessionService(IVerificationSessionRepository sessions, ISessionOperationStore operations, TimeProvider clock,
    IValidator<CreateSessionCommand> createValidator, IValidator<ChangeSessionCommand> changeValidator,
    IValidator<GetSessionQuery> getValidator, IProgressWriter? progress = null, CapturePolicy? capturePolicy = null)
{
    public async Task<Result<SessionSnapshot>> GetAsync(Guid tenantId, Guid verificationId, Guid correlationId, CancellationToken cancellationToken)
    {
        await getValidator.ValidateAndThrowAsync(new GetSessionQuery(tenantId, verificationId, correlationId), cancellationToken);

        await operations.BeginAsync(tenantId, $"session:{verificationId:N}", cancellationToken);
        var session = await sessions.FindAsync(new TenantId(tenantId), new VerificationId(verificationId), cancellationToken);
        if (session is null)
        {
            return SessionResults.Failure(SessionError.SESSION_NOT_FOUND);
        }

        Expire(session, correlationId);
        await operations.CommitAsync(cancellationToken);
        return Snapshot(session);
    }

    public async Task<Result<SessionSnapshot>> CreateAsync(SessionCaller caller, string externalReference, string key, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(new CreateSessionCommand(caller, externalReference, key), cancellationToken);
        var reference = new ExternalReference(externalReference);
        return await ExecuteRequestAsync(caller, SessionOperation.Create, Guid.Empty, null, reference, key, cancellationToken);
    }

    public async Task<Result<SessionSnapshot>> ChangeAsync(SessionCaller caller, Guid verificationId, long expectedVersion,
        SessionOperation operation, string key, CancellationToken cancellationToken)
    {
        await changeValidator.ValidateAndThrowAsync(new ChangeSessionCommand(caller, verificationId, expectedVersion, operation, key), cancellationToken);
        return await ExecuteRequestAsync(caller, operation, verificationId, expectedVersion, null, key, cancellationToken);
    }

    private Task<Result<SessionSnapshot>> ExecuteRequestAsync(SessionCaller caller, SessionOperation operation, Guid id,
        long? version, ExternalReference? reference, string key, CancellationToken cancellationToken)
    {
        var referenceHash = string.Empty;
        if (reference is not null)
        {
            referenceHash = SessionFingerprint.Hash(reference.Value);
        }

        var context = new OperationContext(caller.TenantId, caller.CorrelationId, SessionFingerprint.Hash(key),
            SessionFingerprint.Request(operation, id, version, referenceHash), operation);
        return ExecuteAsync(context, id, version, reference, TimeSpan.FromMinutes(caller.LifetimeMinutes), cancellationToken);
    }

    private async Task<Result<SessionSnapshot>> ExecuteAsync(OperationContext context, Guid verificationId, long? expectedVersion,
        ExternalReference? reference, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        await operations.BeginAsync(context.TenantId, $"{context.Operation}:{context.KeyHash}", cancellationToken);
        var existing = await operations.FindAsync(context, cancellationToken);
        if (existing is not null)
        {
            await operations.RollbackAsync(cancellationToken);
            if (!string.Equals(existing.RequestHash, context.RequestHash, StringComparison.Ordinal))
            {
                return SessionResults.Failure(SessionError.IDEMPOTENCY_CONFLICT);
            }

            return existing.Result;
        }

        Result<SessionSnapshot> result;
        if (context.Operation == SessionOperation.Create)
        {
            result = await CreateAsync(context, reference!, lifetime, cancellationToken);
        }
        else
        {
            result = await ChangeAsync(context, verificationId, expectedVersion, cancellationToken);
        }

        operations.Record(context, result);
        await operations.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<Result<SessionSnapshot>> CreateAsync(OperationContext context, ExternalReference reference, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        var referenceHash = SessionFingerprint.Hash(reference.Value);
        await operations.LockReferenceAsync(context.TenantId, referenceHash, cancellationToken);
        var activeId = await sessions.FindActiveIdAsync(new TenantId(context.TenantId), referenceHash, cancellationToken);
        if (activeId is not null)
        {
            await operations.LockSessionAsync(context.TenantId, activeId.Value, cancellationToken);
            var active = await sessions.FindAsync(new TenantId(context.TenantId), activeId, cancellationToken)
                ?? throw new InvalidOperationException("Active session disappeared inside a transaction.");
            Expire(active, context.CorrelationId);
            if (active.IsActive)
            {
                return SessionResults.Failure(SessionError.EXTERNAL_REFERENCE_ACTIVE);
            }
        }

        // Use the same microsecond precision for persistence, the response and idempotent replay.
        var observedAt = clock.GetUtcNow();
        var createdAt = observedAt.AddTicks(-(observedAt.Ticks % TimeSpan.TicksPerMicrosecond));
        var session = VerificationSession.Create(new TenantId(context.TenantId), referenceHash, createdAt, lifetime);
        sessions.Add(session);
        Audit(session, context.CorrelationId, SessionAuditAction.CREATED);
        return Snapshot(session, HttpStatusCode.Created);
    }

    private async Task<Result<SessionSnapshot>> ChangeAsync(OperationContext context, Guid verificationId, long? expectedVersion, CancellationToken cancellationToken)
    {
        await operations.LockSessionAsync(context.TenantId, verificationId, cancellationToken);
        var session = await sessions.FindAsync(new TenantId(context.TenantId), new VerificationId(verificationId), cancellationToken);
        if (session is null)
        {
            return SessionResults.Failure(SessionError.SESSION_NOT_FOUND);
        }

        var now = clock.GetUtcNow();
        Expire(session, context.CorrelationId, now);
        if (session.Status == SessionStatus.EXPIRED)
        {
            return SessionResults.Failure(SessionError.SESSION_EXPIRED);
        }

        if (session.Version != expectedVersion)
        {
            return SessionResults.Failure(SessionError.VERSION_CONFLICT);
        }

        if (context.Operation == SessionOperation.Cancel && session.Status == SessionStatus.CANCELLED)
        {
            return Snapshot(session);
        }

        if (!session.IsActive)
        {
            return SessionResults.Failure(SessionError.SESSION_TERMINAL);
        }

        switch (context.Operation)
        {
            case SessionOperation.Resume:
                session.Resume(now);
                Audit(session, context.CorrelationId, SessionAuditAction.RESUMED);
                break;
            case SessionOperation.Cancel:
                session.Cancel(now);
                operations.Audit(new SessionAudit(context.TenantId, verificationId, context.CorrelationId,
                    SessionAuditAction.CANCELLATION_REQUESTED, session.Version - 1, now));
                Audit(session, context.CorrelationId, SessionAuditAction.CANCELLED);
                break;
            case SessionOperation.RetryDocument:
                if (session.Status != SessionStatus.DOCUMENT_RETRY_REQUIRED ||
                    session.CurrentAttempt >= (capturePolicy?.MaximumAttempts ?? 3))
                {
                    return SessionResults.Failure(SessionError.SESSION_TERMINAL);
                }
                session.RestartCapture(now);
                progress?.Append(session, context.CorrelationId, EventNames.StateChanged);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(context));
        }

        return Snapshot(session);
    }

    private void Expire(VerificationSession session, Guid correlationId, DateTimeOffset? observedAt = null)
    {
        if (session.Expire(observedAt ?? clock.GetUtcNow()))
        {
            Audit(session, correlationId, SessionAuditAction.EXPIRED);
        }
    }

    private void Audit(VerificationSession session, Guid correlationId, SessionAuditAction action)
    {
        operations.Audit(new SessionAudit(session.TenantId.Value, session.Id.Value, correlationId, action,
            session.Version, clock.GetUtcNow()));
    }

    private static Result<SessionSnapshot> Snapshot(VerificationSession session, HttpStatusCode statusCode = HttpStatusCode.OK) =>
        Result<SessionSnapshot>.Success(new SessionSnapshot(session.TenantId.Value, session.Id.Value, session.Status.ToString(),
            session.CurrentAttempt, session.Version, session.CreatedAt, session.ExpiresAt), statusCode);
}
