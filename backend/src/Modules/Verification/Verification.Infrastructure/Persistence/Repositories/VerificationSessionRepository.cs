using Verification.Application.Interfaces.Repositories;
using Verification.Domain.Entities;
using Verification.Domain.ValueObjects;
using Verification.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Verification.Infrastructure.Persistence.Repositories;

public sealed class VerificationSessionRepository(VerificationDbContext database) : IVerificationSessionRepository
{
    public Task<VerificationSession?> FindAsync(TenantId tenantId, VerificationId verificationId, CancellationToken cancellationToken) =>
        database.Sessions.Where(session => session.TenantId == tenantId && session.Id == verificationId)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<VerificationId?> FindActiveIdAsync(TenantId tenantId, string referenceHash, CancellationToken cancellationToken) =>
        database.Sessions.Where(session => session.TenantId == tenantId && session.ExternalReferenceHash == referenceHash && session.IsActive)
            .Select(session => session.Id).SingleOrDefaultAsync(cancellationToken);

    public void Add(VerificationSession session)
    {
        database.Sessions.Add(session);
    }
}
