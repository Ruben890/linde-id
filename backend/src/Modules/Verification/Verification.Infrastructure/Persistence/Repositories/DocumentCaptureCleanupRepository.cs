using Microsoft.EntityFrameworkCore;
using Verification.Application.Constants.Events;
using Verification.Domain.Entities.Captures;
using Verification.Domain.Enums;
using Verification.Domain.Enums.Captures;
using Verification.Infrastructure.Persistence.Contexts;
using Verification.Infrastructure.Persistence.Entities;
using Verification.Infrastructure.Persistence.Entities.Events;

namespace Verification.Infrastructure.Persistence.Repositories;

public sealed class DocumentCaptureCleanupRepository(VerificationDbContext database)
{
    private const string PurgedSnapshot = "s3-purged-v1";

    public Task<List<DocumentCaptureCleanupCandidate>> FindAsync(string snapshotVersion, DateTimeOffset now,
        CancellationToken token) =>
        (
            from capture in Eligible(snapshotVersion)
            join session in database.Set<CaptureCleanupSession>()
                on new { capture.TenantId, Id = capture.VerificationId } equals new { session.TenantId, session.Id }
            where (capture.Side == CaptureSide.FRONT || capture.Side == CaptureSide.BACK) &&
                (capture.AttemptNumber < session.CurrentAttempt ||
                 (capture.AttemptNumber == session.CurrentAttempt &&
                  (session.Status == SessionStatus.COMPLETED || session.Status == SessionStatus.REJECTED ||
                   session.Status == SessionStatus.DOCUMENT_RETRY_REQUIRED)) ||
                 database.Set<SessionEventRow>().Any(row => row.TenantId == capture.TenantId &&
                     row.VerificationId == capture.VerificationId && row.AttemptNumber == capture.AttemptNumber &&
                     row.EventType == EventNames.DocumentAttemptClosed))
            orderby capture.ExpiresAt > now, capture.ExpiresAt, capture.Id
            select new DocumentCaptureCleanupCandidate(capture.Id, capture.TenantId, capture.BlobId, capture.ExpiresAt <= now))
            .Take(32)
            .ToListAsync(token);

    public async Task MarkPurgedAsync(IReadOnlyList<DocumentCaptureCleanupCandidate> completed, string snapshotVersion,
        DateTimeOffset now, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        foreach (var tenant in completed.GroupBy(capture => capture.TenantId))
        {
            var captureIds = tenant.Select(capture => capture.Id).ToArray();
            await Eligible(snapshotVersion).Where(capture => capture.TenantId == tenant.Key &&
                    captureIds.Contains(capture.Id) && capture.ExpiresAt <= now)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(capture => capture.Snapshot, PurgedSnapshot)
                    .SetProperty(capture => capture.Status, CaptureStatus.SUPERSEDED), token);
        }

        await transaction.CommitAsync(token);
    }

    private IQueryable<Capture> Eligible(string snapshotVersion) =>
        database.Set<Capture>().Where(capture => capture.Snapshot == null || capture.Snapshot == snapshotVersion);
}
