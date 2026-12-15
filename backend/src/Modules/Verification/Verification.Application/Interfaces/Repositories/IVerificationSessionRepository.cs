using Verification.Domain.Entities;
using Verification.Domain.ValueObjects;

namespace Verification.Application.Interfaces.Repositories;

public interface IVerificationSessionRepository
{
    Task<VerificationSession?> FindAsync(TenantId tenantId, VerificationId verificationId, CancellationToken cancellationToken);

    Task<VerificationId?> FindActiveIdAsync(TenantId tenantId, string referenceHash, CancellationToken cancellationToken);

    void Add(VerificationSession session);
}
