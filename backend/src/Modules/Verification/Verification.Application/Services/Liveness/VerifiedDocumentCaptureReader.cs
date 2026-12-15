using Commons.Contracts.Documents.Events;
using Verification.Application.Constants.Events;
using Verification.Application.Interfaces.Events;
using Verification.Application.Interfaces.Repositories;
using Verification.Domain.Entities;
using Verification.Domain.Entities.Captures;
using Verification.Domain.Enums.Captures;
using Verification.Domain.Enums.Scanner;

namespace Verification.Application.Services.Liveness;

public sealed class VerifiedDocumentCaptureReader(ICaptureRepository captures, IProgressWriter progress)
{
    public async Task<Capture?> FindFrontAsync(VerificationSession session, CancellationToken token)
    {
        if (session.DocumentProfile is null)
        {
            return null;
        }

        var tenant = session.TenantId.Value;
        var sides = await captures.CurrentAsync(tenant, session.Id.Value, session.CurrentAttempt, token);
        var eventType = DocumentProgressEvents.Name(DocumentProgressStage.CompanyMatched);
        var front = sides.SingleOrDefault(capture => capture.Side == CaptureSide.FRONT &&
            capture.Status == CaptureStatus.ACCEPTED);
        if (front is null || !await progress.HasCaptureEventAsync(tenant, front.Id, eventType, token))
        {
            return null;
        }

        if (session.DocumentProfile == ScannerDocumentProfile.PASSPORT)
        {
            return front;
        }

        var back = sides.SingleOrDefault(capture => capture.Side == CaptureSide.BACK &&
            capture.Status == CaptureStatus.ACCEPTED);
        return back is not null && await progress.HasCaptureEventAsync(tenant, back.Id, eventType, token)
            ? front
            : null;
    }
}
