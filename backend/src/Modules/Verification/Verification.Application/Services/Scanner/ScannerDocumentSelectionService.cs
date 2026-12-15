using System.Net;
using Commons.Application.DTOs.Results;
using Commons.Application.Interfaces.Security;
using Commons.Contracts.Documents.Formatting;
using FluentValidation;
using Verification.Application.DTOs.Scanner;
using Verification.Application.Enums;
using Verification.Application.Interfaces.Persistence;
using Verification.Application.Interfaces.Repositories;
using Verification.Application.Interfaces.Scanner;
using Verification.Domain.Enums;
using Verification.Domain.ValueObjects;

namespace Verification.Application.Services.Scanner;

public sealed class ScannerDocumentSelectionService(IScannerGrantRepository grants,
    IVerificationSessionRepository sessions, ISessionOperationStore operations,
    IValidator<SelectScannerDocument> validator, TimeProvider clock, ISecretCipher cipher)
{
    public async Task<Result<bool>> SelectAsync(SelectScannerDocument request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        await operations.BeginAsync(request.TenantId, $"document-profile:{request.VerificationId:N}", cancellationToken);
        await operations.LockSessionAsync(request.TenantId, request.VerificationId, cancellationToken);
        var session = await sessions.FindAsync(new TenantId(request.TenantId), new VerificationId(request.VerificationId), cancellationToken);
        if (session is null || !session.IsActive || session.ExpiresAt <= clock.GetUtcNow())
        {
            return Result<bool>.Failure(HttpStatusCode.Conflict, ScannerError.SESSION_UNAVAILABLE.ToString());
        }
        var selected = await grants.FindDocumentProfileAsync(request.TenantId, request.VerificationId, cancellationToken);
        if ((selected.HasValue && selected != request.DocumentProfile) ||
            (session.DocumentProfile.HasValue && session.DocumentProfile != request.DocumentProfile))
        {
            return Result<bool>.Failure(HttpStatusCode.Conflict, ScannerError.GRANT_INVALID.ToString());
        }
        var normalized = DocumentNumberBinding.Normalize(request.DocumentNumber);
        var hash = normalized is null ? null : cipher.LookupHash(normalized,
            DocumentNumberBinding.Purpose(request.TenantId, request.VerificationId));
        if (session.DocumentNumberHash is not null)
        {
            return request.DocumentNumber is null || hash == session.DocumentNumberHash
                ? Result<bool>.Success(true)
                : Result<bool>.Failure(HttpStatusCode.Conflict, ScannerError.GRANT_INVALID.ToString());
        }
        if (hash is null)
        {
            return Result<bool>.Failure(HttpStatusCode.BadRequest, ScannerError.GRANT_INVALID.ToString());
        }
        if (session.Status is not (SessionStatus.CREATED or SessionStatus.WAITING_FOR_DEVICE))
        {
            return Result<bool>.Failure(HttpStatusCode.Conflict, ScannerError.GRANT_INVALID.ToString());
        }
        var grant = await grants.FindSessionGrantAsync(request.TenantId, request.VerificationId, cancellationToken);
        grant?.SelectDocument(request.DocumentProfile);
        session.BindDocument(request.DocumentProfile, hash, clock.GetUtcNow());
        await operations.CommitAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
