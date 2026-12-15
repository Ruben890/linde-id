using Commons.Application.Storage;
using Verification.Infrastructure.Configuration.Options;
using Verification.Infrastructure.Persistence.Entities;
using Verification.Infrastructure.Persistence.Repositories;

namespace Verification.Infrastructure.Storage;

public sealed class DocumentCaptureCleanup(DocumentCaptureCleanupRepository repository, ICaptureObjectStorage objects,
    CaptureProcessingOptions storage, TimeProvider clock)
{
    public async Task<int> SweepAsync(CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var snapshotVersion = objects.SnapshotVersion;
        var candidates = await repository.FindAsync(snapshotVersion, now, token);
        var completed = new List<DocumentCaptureCleanupCandidate>();
        var failures = 0;
        foreach (var capture in candidates)
        {
            try
            {
                var snapshot = await objects.PurgeAsync(storage.Container, objects.SnapshotKey(capture.BlobId), token);
                var original = await objects.PurgeAsync(storage.Container, capture.BlobId.ToString("N"), token);
                // A signed PUT can recreate the original until its authorization expires.
                if (snapshot && original && capture.CanMark)
                {
                    completed.Add(capture);
                }
            }
            catch (IOException)
            {
                failures++;
            }
        }
        if (completed.Count == 0)
        {
            return failures;
        }

        await repository.MarkPurgedAsync(completed, snapshotVersion, now, token);
        return failures;
    }
}
