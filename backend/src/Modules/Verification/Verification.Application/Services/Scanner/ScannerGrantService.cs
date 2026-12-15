using System.Net;
using Commons.Application.DTOs.Results;
using FluentValidation;
using Verification.Application.Configuration;
using Verification.Application.DTOs.Scanner;
using Verification.Application.Enums;
using Verification.Application.Interfaces.Persistence;
using Verification.Application.Interfaces.Repositories;
using Verification.Application.Interfaces.Scanner;
using Verification.Application.Services.Cryptography;
using Verification.Domain.Entities.Scanner;
using Verification.Domain.Entities;
using Verification.Domain.Enums.Scanner;
using Verification.Domain.ValueObjects;

namespace Verification.Application.Services.Scanner;

public sealed class ScannerGrantService(IScannerGrantRepository grants, IVerificationSessionRepository sessions,
    ISessionOperationStore operations, IScannerSecret secrets, IScannerParentAccess parents, ScannerPolicy policy,
    TimeProvider clock, IValidator<IssueScannerGrant> validator)
{
    public async Task<Result<ScannerCredential>> IssueAsync(IssueScannerGrant request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var key = SessionFingerprint.Hash(request.IdempotencyKey);
        await operations.BeginAsync(request.TenantId, $"scanner:{request.Kind}:{key}", cancellationToken);
        await operations.LockSessionAsync(request.TenantId, request.VerificationId, cancellationToken);
        var session = await sessions.FindAsync(new TenantId(request.TenantId), new VerificationId(request.VerificationId), cancellationToken);
        var now = clock.GetUtcNow();
        if (session is null || !session.IsActive || session.ExpiresAt <= now ||
            !await parents.IsActiveAsync(request.TenantId, request.CredentialId, cancellationToken))
        { return Fail(HttpStatusCode.Conflict, ScannerError.SESSION_UNAVAILABLE); }
        var existing = await grants.FindKeyAsync(request.TenantId, request.Kind, key, cancellationToken);
        if (existing is not null)
        {
            if (existing.VerificationId != request.VerificationId || existing.CredentialId != request.CredentialId || existing.RequestedValidityMinutes != request.ValidityMinutes || (request.DocumentProfile.HasValue && existing.DocumentProfile != request.DocumentProfile))
            { return Fail(HttpStatusCode.Conflict, ScannerError.IDEMPOTENCY_CONFLICT); }
            if (existing.ExpiresAt <= now)
            { return Fail(HttpStatusCode.Gone, ScannerError.GRANT_EXPIRED); }
            return Result<ScannerCredential>.Success(Credential(existing, session));
        }
        var selectedProfile = session.DocumentProfile ?? await grants.FindDocumentProfileAsync(request.TenantId, request.VerificationId, cancellationToken);
        if (selectedProfile.HasValue && request.DocumentProfile.HasValue && selectedProfile != request.DocumentProfile)
        {
            return Fail(HttpStatusCode.Conflict, ScannerError.GRANT_INVALID);
        }
        var documentProfile = request.DocumentProfile ?? selectedProfile;
        var minutes = request.Kind == ScannerGrantKind.Token ? policy.TokenMinutes : request.ValidityMinutes ?? policy.PairingMinutes;
        var expiry = new DateTimeOffset(Math.Min(session.ExpiresAt.UtcTicks, now.AddMinutes(minutes).UtcTicks) / 10 * 10, TimeSpan.Zero);
        var id = Guid.NewGuid();
        var grant = ScannerGrant.Issue(id, request.TenantId, request.VerificationId, request.CredentialId,
            request.CorrelationId, request.Kind, SessionFingerprint.Hash(secrets.Create(id, request.Kind)), key, now, expiry, documentProfile, request.ValidityMinutes);
        grants.Add(grant);
        await operations.CommitAsync(cancellationToken);
        return Result<ScannerCredential>.Success(Credential(grant, session), HttpStatusCode.Created);
    }

    public async Task<Result<ScannerCredential>> RedeemAsync(string code, string key, Guid correlationId, CancellationToken cancellationToken)
    {
        if (code.Length != 64 || !code.All(char.IsAsciiHexDigit) || key.Length is < 1 or > 128 || !key.All(c => c is >= '!' and <= '~'))
        { return Fail(HttpStatusCode.BadRequest, ScannerError.GRANT_INVALID); }
        var hash = SessionFingerprint.Hash(code);
        await operations.BeginAsync(Guid.Empty, $"pairing:{hash}", cancellationToken);
        var pairing = await grants.FindHashAsync(hash, cancellationToken);
        var now = clock.GetUtcNow();
        if (pairing is null || pairing.Kind != ScannerGrantKind.Pairing || pairing.ExpiresAt <= now)
        { return Fail(HttpStatusCode.Gone, ScannerError.GRANT_EXPIRED); }
        await operations.LockSessionAsync(pairing.TenantId, pairing.VerificationId, cancellationToken);
        var session = await sessions.FindAsync(new TenantId(pairing.TenantId), new VerificationId(pairing.VerificationId), cancellationToken);
        if (session is null || !session.IsActive || session.ExpiresAt <= now ||
            !await parents.IsActiveAsync(pairing.TenantId, pairing.CredentialId, cancellationToken))
        { return Fail(HttpStatusCode.Conflict, ScannerError.SESSION_UNAVAILABLE); }
        var keyHash = SessionFingerprint.Hash(key);
        if (pairing.RedeemedTokenId is { } issued)
        {
            if (pairing.RedemptionHash != keyHash)
            { return Fail(HttpStatusCode.Conflict, ScannerError.PAIRING_ALREADY_USED); }
            var previous = await grants.FindAsync(issued, cancellationToken);
            if (previous is null || previous.ExpiresAt <= now)
            { return Fail(HttpStatusCode.Gone, ScannerError.GRANT_EXPIRED); }
            return Result<ScannerCredential>.Success(Credential(previous, session));
        }
        var tokenId = Guid.NewGuid();
        var expiry = new DateTimeOffset(Math.Min(session.ExpiresAt.UtcTicks, now.AddMinutes(policy.TokenMinutes).UtcTicks) / 10 * 10, TimeSpan.Zero);
        var token = ScannerGrant.Issue(tokenId, pairing.TenantId, pairing.VerificationId, pairing.CredentialId,
            correlationId, ScannerGrantKind.Token, SessionFingerprint.Hash(secrets.Create(tokenId, ScannerGrantKind.Token)),
            SessionFingerprint.Hash($"pairing:{pairing.Id:N}"), now, expiry, session.DocumentProfile ?? pairing.DocumentProfile);
        pairing.Redeem(tokenId, keyHash, now);
        grants.Add(token);
        await operations.CommitAsync(cancellationToken);
        return Result<ScannerCredential>.Success(Credential(token, session), HttpStatusCode.Created);
    }

    public async Task<ScannerAccess?> AuthenticateAsync(string token, CancellationToken cancellationToken)
    {
        if (token.Length != 64 || !token.All(char.IsAsciiHexDigit))
        { return null; }
        var grant = await grants.FindHashAsync(SessionFingerprint.Hash(token), cancellationToken);
        if (grant is null || grant.Kind != ScannerGrantKind.Token || grant.ExpiresAt <= clock.GetUtcNow() ||
            !await parents.IsActiveAsync(grant.TenantId, grant.CredentialId, cancellationToken))
        { return null; }
        if (!await grants.IsSessionAvailableAsync(grant.TenantId, grant.VerificationId, clock.GetUtcNow(), cancellationToken))
        { return null; }
        return new ScannerAccess(grant.TenantId, grant.VerificationId, grant.CredentialId, grant.ExpiresAt);
    }

    private ScannerCredential Credential(ScannerGrant grant, VerificationSession session) => new(grant.VerificationId, secrets.Create(grant.Id, grant.Kind), grant.ExpiresAt, session.DocumentProfile ?? grant.DocumentProfile, session.DocumentNumberHash is not null);

    private static Result<ScannerCredential> Fail(HttpStatusCode status, ScannerError code) => Result<ScannerCredential>.Failure(status, code.ToString());
}
