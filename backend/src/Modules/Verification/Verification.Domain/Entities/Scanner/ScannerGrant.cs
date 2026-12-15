using Verification.Domain.Enums.Scanner;

namespace Verification.Domain.Entities.Scanner;

public sealed class ScannerGrant
{
    private ScannerGrant() { }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid VerificationId { get; private set; }
    public Guid CredentialId { get; private set; }
    public Guid CorrelationId { get; private set; }
    public ScannerDocumentProfile? DocumentProfile { get; private set; }
    public int? RequestedValidityMinutes { get; private set; }
    public ScannerGrantKind Kind { get; private set; }
    public string SecretHash { get; private set; } = string.Empty;
    public string KeyHash { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; private set; }
    public Guid? RedeemedTokenId { get; private set; }
    public string? RedemptionHash { get; private set; }

    public static ScannerGrant Issue(Guid id, Guid tenant, Guid session, Guid credential, Guid correlation,
        ScannerGrantKind kind, string hash, string key, DateTimeOffset now, DateTimeOffset expires, ScannerDocumentProfile? documentProfile = null, int? requestedValidityMinutes = null)
    {
        if (new[] { id, tenant, session, credential, correlation }.Any(value => value == Guid.Empty) ||
            !Enum.IsDefined(kind) || (requestedValidityMinutes.HasValue && (kind != ScannerGrantKind.Pairing || requestedValidityMinutes is < 1 or > 30)) || (documentProfile.HasValue && !Enum.IsDefined(documentProfile.Value)) || hash.Length != 64 || key.Length != 64 || expires <= now)
        { throw new ArgumentException("Invalid scanner grant."); }
        return new ScannerGrant
        {
            Id = id,
            TenantId = tenant,
            VerificationId = session,
            CredentialId = credential,
            CorrelationId = correlation,
            Kind = kind,
            DocumentProfile = documentProfile,
            RequestedValidityMinutes = requestedValidityMinutes,
            SecretHash = hash,
            KeyHash = key,
            ExpiresAt = expires
        };
    }

    public void SelectDocument(ScannerDocumentProfile profile)
    {
        if (!Enum.IsDefined(profile) || (DocumentProfile.HasValue && DocumentProfile != profile))
        {
            throw new InvalidOperationException("Document selection is already bound.");
        }
        DocumentProfile = profile;
    }

    public void Redeem(Guid token, string requestHash, DateTimeOffset now)
    {
        if (Kind != ScannerGrantKind.Pairing || RedeemedTokenId is not null || ExpiresAt <= now || token == Guid.Empty || requestHash.Length != 64)
        { throw new InvalidOperationException("Pairing is unavailable."); }
        RedeemedTokenId = token;
        RedemptionHash = requestHash;
    }
}
