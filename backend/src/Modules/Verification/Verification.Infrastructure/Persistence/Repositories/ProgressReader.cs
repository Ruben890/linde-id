using Microsoft.EntityFrameworkCore;
using Verification.Application.DTOs.Events;
using Verification.Application.Interfaces.Events;
using Verification.Domain.ValueObjects;
using Verification.Infrastructure.Persistence.Contexts;
using Verification.Infrastructure.Persistence.Entities.Events;
namespace Verification.Infrastructure.Persistence.Repositories;

public sealed class ProgressReader(VerificationDbContext database) : IProgressReader
{
    public Task<DateTimeOffset?> SessionExpiryAsync(Guid tenantId, Guid verificationId, CancellationToken cancellationToken) =>
        database.Sessions.AsNoTracking().Where(row => row.TenantId == new TenantId(tenantId) && row.Id == new VerificationId(verificationId))
            .Select(row => (DateTimeOffset?)row.ExpiresAt).SingleOrDefaultAsync(cancellationToken);

    public async Task<long> LatestAsync(Guid tenantId, Guid verificationId, CancellationToken cancellationToken) =>
        await database.Set<SessionEventRow>().Where(row => row.TenantId == tenantId && row.VerificationId == verificationId)
            .MaxAsync(row => (long?)row.Sequence, cancellationToken) ?? 0;

    public async Task<IReadOnlyList<SessionProgress>> ReadAsync(Guid tenantId, Guid verificationId, long after, CancellationToken cancellationToken) =>
        await database.Set<SessionEventRow>().AsNoTracking().Where(row => row.TenantId == tenantId && row.VerificationId == verificationId && row.Sequence > after)
            .OrderBy(row => row.Sequence).Take(100).Select(row => new SessionProgress(row.Sequence, row.EventType,
                row.VerificationId, row.Version, row.CaptureId, row.Side, row.Action, row.AttemptNumber, row.Reason)).ToArrayAsync(cancellationToken);
}
