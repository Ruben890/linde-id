using Verification.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Verification.Application.Interfaces.Scanner;
using Verification.Domain.Entities.Scanner;
using Verification.Domain.Enums.Scanner;
using Verification.Infrastructure.Persistence.Contexts;

namespace Verification.Infrastructure.Persistence.Repositories;

public sealed class ScannerGrantRepository(VerificationDbContext database) : IScannerGrantRepository
{
    public Task<ScannerGrant?> FindKeyAsync(Guid tenantId, ScannerGrantKind kind, string keyHash, CancellationToken cancellationToken) =>
        database.Set<ScannerGrant>().SingleOrDefaultAsync(row => row.TenantId == tenantId && row.Kind == kind && row.KeyHash == keyHash, cancellationToken);

    public Task<ScannerGrant?> FindHashAsync(string hash, CancellationToken cancellationToken) =>
        database.Set<ScannerGrant>().SingleOrDefaultAsync(row => row.SecretHash == hash, cancellationToken);

    public Task<ScannerGrant?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        database.Set<ScannerGrant>().SingleOrDefaultAsync(row => row.Id == id, cancellationToken);

    public Task<ScannerGrant?> FindSessionGrantAsync(Guid tenantId, Guid verificationId, CancellationToken cancellationToken) =>
        database.Set<ScannerGrant>().Where(row => row.TenantId == tenantId && row.VerificationId == verificationId)
            .OrderBy(row => row.Id).FirstOrDefaultAsync(cancellationToken);

    public Task<bool> IsSessionAvailableAsync(Guid tenantId, Guid verificationId, DateTimeOffset now, CancellationToken cancellationToken) =>
        database.Sessions.AnyAsync(row => row.TenantId == new TenantId(tenantId) && row.Id == new VerificationId(verificationId) && row.ExpiresAt > now, cancellationToken);

    public Task<ScannerDocumentProfile?> FindDocumentProfileAsync(Guid tenantId, Guid verificationId, CancellationToken cancellationToken) =>
        database.Set<ScannerGrant>().Where(row => row.TenantId == tenantId && row.VerificationId == verificationId && row.DocumentProfile != null)
            .Select(row => row.DocumentProfile).Distinct().SingleOrDefaultAsync(cancellationToken);

    public void Add(ScannerGrant grant) => database.Set<ScannerGrant>().Add(grant);
}
