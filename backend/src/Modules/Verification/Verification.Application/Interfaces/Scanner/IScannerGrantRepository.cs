using Verification.Domain.Entities.Scanner;
using Verification.Domain.Enums.Scanner;

namespace Verification.Application.Interfaces.Scanner;

public interface IScannerGrantRepository
{
    Task<ScannerGrant?> FindKeyAsync(Guid tenantId, ScannerGrantKind kind, string keyHash, CancellationToken cancellationToken);
    Task<ScannerGrant?> FindHashAsync(string hash, CancellationToken cancellationToken);
    Task<ScannerGrant?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task<ScannerGrant?> FindSessionGrantAsync(Guid tenantId, Guid verificationId, CancellationToken cancellationToken);
    Task<bool> IsSessionAvailableAsync(Guid tenantId, Guid verificationId, DateTimeOffset now, CancellationToken cancellationToken);

    Task<ScannerDocumentProfile?> FindDocumentProfileAsync(Guid tenantId, Guid verificationId, CancellationToken cancellationToken);

    void Add(ScannerGrant grant);
}
