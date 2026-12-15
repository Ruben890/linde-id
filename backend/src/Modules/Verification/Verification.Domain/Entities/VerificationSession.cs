using Verification.Domain.Enums;
using Verification.Domain.ValueObjects;
using Verification.Domain.Enums.Scanner;

namespace Verification.Domain.Entities;

public sealed class VerificationSession
{
    private VerificationSession()
    {
    }

    public VerificationId Id { get; private set; } = null!;
    public TenantId TenantId { get; private set; } = null!;
    public string ExternalReferenceHash { get; private set; } = string.Empty;
    public SessionStatus Status { get; private set; }
    public int CurrentAttempt { get; private set; }
    public long Version { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? LastResumedAt { get; private set; }
    public string? DocumentNumberHash { get; private set; }
    public ScannerDocumentProfile? DocumentProfile { get; private set; }

    public void BindDocument(ScannerDocumentProfile profile, string numberHash, DateTimeOffset now)
    {
        EnsureActive(now);
        if (!Enum.IsDefined(profile) || numberHash.Length != 64 || !numberHash.All(char.IsAsciiHexDigit) ||
            DocumentNumberHash is not null || Status is not (SessionStatus.CREATED or SessionStatus.WAITING_FOR_DEVICE))
        {
            throw new InvalidOperationException("Document declaration cannot be changed.");
        }
        DocumentProfile = profile;
        DocumentNumberHash = numberHash;
        Version++;
    }

    public static VerificationSession Create(TenantId tenantId, string referenceHash, DateTimeOffset now, TimeSpan lifetime)
    {
        ArgumentNullException.ThrowIfNull(tenantId);
        if (referenceHash.Length != 64 || !referenceHash.All(char.IsAsciiHexDigit) || lifetime <= TimeSpan.Zero)
        {
            throw new ArgumentException("Invalid session policy or reference digest.");
        }

        return new VerificationSession
        {
            Id = new VerificationId(Guid.NewGuid()),
            TenantId = tenantId,
            ExternalReferenceHash = referenceHash,
            Status = SessionStatus.CREATED,
            CurrentAttempt = 1,
            Version = 1,
            IsActive = true,
            CreatedAt = now,
            ExpiresAt = now.Add(lifetime)
        };
    }

    public bool Expire(DateTimeOffset now)
    {
        if (!IsActive || now < ExpiresAt)
        {
            return false;
        }

        Status = SessionStatus.EXPIRED;
        IsActive = false;
        Version++;
        return true;
    }

    public void Resume(DateTimeOffset now)
    {
        EnsureActive(now);
        LastResumedAt = now;
        Version++;
    }

    public void Cancel(DateTimeOffset now)
    {
        EnsureActive(now);
        // Cancellation transitions persist atomically; processors must recheck active session state.
        Status = SessionStatus.CANCELLATION_REQUESTED;
        Version++;
        Status = SessionStatus.CANCELLED;
        IsActive = false;
        Version++;
    }

    public void SetCaptureStage(SessionStatus status, DateTimeOffset now)
    {
        EnsureActive(now);
        if (status is not (SessionStatus.FRONT_PENDING or SessionStatus.FRONT_PROCESSING or
            SessionStatus.BACK_PENDING or SessionStatus.BACK_PROCESSING or SessionStatus.FACE_PENDING or
            SessionStatus.FACE_PROCESSING or SessionStatus.DOCUMENT_VALIDATING or SessionStatus.REVIEW_REQUIRED))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }
        Status = status;
        Version++;
        if (status == SessionStatus.REVIEW_REQUIRED)
        {
            IsActive = false;
        }
    }

    public void RejectDocumentAttempt(DateTimeOffset now, int maximumAttempts)
    {
        EnsureActive(now);
        Status = CurrentAttempt < maximumAttempts ? SessionStatus.DOCUMENT_RETRY_REQUIRED : SessionStatus.REJECTED;
        IsActive = Status == SessionStatus.DOCUMENT_RETRY_REQUIRED;
        Version++;
    }

    public void CompleteAfterLiveness(DateTimeOffset now)
    {
        EnsureActive(now);
        if (Status is not (SessionStatus.DOCUMENT_VALIDATING or SessionStatus.FACE_PENDING or SessionStatus.FACE_PROCESSING))
        {
            throw new InvalidOperationException("Verification has no pending liveness outcome.");
        }

        Status = SessionStatus.COMPLETED;
        IsActive = false;
        Version++;
    }

    public void RestartCapture(DateTimeOffset now)
    {
        EnsureActive(now);
        CurrentAttempt++;
        Status = SessionStatus.FRONT_PENDING;
        Version++;
    }

    private void EnsureActive(DateTimeOffset now)
    {
        if (!IsActive || now >= ExpiresAt)
        {
            throw new InvalidOperationException("Session is not active.");
        }
    }
}
