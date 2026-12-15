using Microsoft.EntityFrameworkCore;
using Verification.Application.Interfaces.Repositories;
using Verification.Domain.Entities.Captures;
using Verification.Domain.Enums.Captures;
using Verification.Infrastructure.Persistence.Contexts;
namespace Verification.Infrastructure.Persistence.Repositories;

public sealed class CaptureRepository(VerificationDbContext database) : ICaptureRepository
{
    public async Task<Capture?> FindAsync(Guid tenantId, Guid captureId, CancellationToken cancellationToken)
    {
        var tracked = database.ChangeTracker.Entries<Capture>().SingleOrDefault(entry => entry.Entity.TenantId == tenantId && entry.Entity.Id == captureId);
        if (tracked is not null)
        {
            await tracked.ReloadAsync(cancellationToken);
            return tracked.State == EntityState.Detached ? null : tracked.Entity;
        }
        return await database.Set<Capture>().SingleOrDefaultAsync(row => row.TenantId == tenantId && row.Id == captureId, cancellationToken);
    }

    public Task<Capture?> FindByBlobAsync(Guid blobId, CancellationToken cancellationToken) =>
        database.Set<Capture>().AsNoTracking().SingleOrDefaultAsync(row => row.BlobId == blobId, cancellationToken);

    public Task<Capture?> FindByKeyAsync(Guid tenantId, string keyHash, CancellationToken cancellationToken) =>
        database.Set<Capture>().SingleOrDefaultAsync(row => row.TenantId == tenantId && row.KeyHash == keyHash, cancellationToken);

    public async Task<IReadOnlyList<Capture>> CurrentAsync(Guid tenantId, Guid verificationId, int attempt, CancellationToken cancellationToken) =>
        await database.Set<Capture>().Where(row => row.TenantId == tenantId && row.VerificationId == verificationId &&
            row.AttemptNumber == attempt && row.Status != CaptureStatus.SUPERSEDED).ToArrayAsync(cancellationToken);

    public void Add(Capture capture) => database.Set<Capture>().Add(capture);
}
