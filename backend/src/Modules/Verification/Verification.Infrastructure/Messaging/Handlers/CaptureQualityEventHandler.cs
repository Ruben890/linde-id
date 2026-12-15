using System.Security.Cryptography;
using System.Text;
using Commons.Application.DTOs.Messaging;
using Commons.Application.Interfaces.Messaging;
using Commons.Infrastructure.Messaging.Persistence.Entities;
using Commons.Infrastructure.Messaging.Persistence.Services;
using Microsoft.EntityFrameworkCore;
using Verification.Application.Constants.Events;
using Verification.Application.DTOs.Events;
using Verification.Application.Interfaces.Persistence;
using Verification.Application.Interfaces.Repositories;
using Verification.Domain.Entities.Captures;
using Verification.Domain.Enums.Captures;
using Verification.Domain.Enums.Scanner;
using Verification.Domain.ValueObjects;
using Verification.Infrastructure.Messaging.Serialization;
using Verification.Infrastructure.Messaging.Validation;
using Verification.Infrastructure.Persistence.Contexts;
using Verification.Infrastructure.Storage.Quality;

namespace Verification.Infrastructure.Messaging.Handlers;

internal sealed class CaptureQualityEventHandler(
    VerificationDbContext database,
    ICaptureRepository captures,
    ISessionOperationStore operations,
    SnapshotQualityAnalyzer analyzer,
    RejectedEventStore<VerificationDbContext> rejected,
    TimeProvider clock) : IEventHandler<CaptureEvent>
{
    public async Task HandleAsync(CaptureEvent uploaded, EventPosition position, CancellationToken token)
    {
        CaptureEventEnvelope.Validate(uploaded, position);
        var capture = await captures.FindAsync(uploaded.TenantId, uploaded.CaptureId, token);
        var session = await FindActiveSessionAsync(uploaded, token);
        if (!Matches(capture, uploaded) || session is null)
        {
            return;
        }

        var id = QualityEventId(uploaded.CaptureId);
        var outbox = database.Set<OutboxRow>();
        if (await outbox.AnyAsync(row => row.Id == id, token))
        {
            return;
        }

        var passportPhoto = session.DocumentProfile == ScannerDocumentProfile.PASSPORT &&
            capture!.Side == CaptureSide.FRONT;
        var reason = await analyzer.AnalyzeAsync(capture!, passportPhoto, token);
        await operations.BeginAsync(uploaded.TenantId, $"session:{uploaded.VerificationId:N}", token);
        capture = await captures.FindAsync(uploaded.TenantId, uploaded.CaptureId, token);
        if (Matches(capture, uploaded) && await FindActiveSessionAsync(uploaded, token) is not null &&
            !await outbox.AnyAsync(row => row.Id == id, token))
        {
            var quality = uploaded with
            {
                EventId = id,
                EventType = EventNames.Quality,
                SchemaVersion = EventNames.SchemaVersion,
                Reason = reason,
                OccurredAt = clock.GetUtcNow()
            };
            outbox.Add(new OutboxRow
            {
                Id = id,
                TenantId = uploaded.TenantId,
                VerificationId = uploaded.VerificationId,
                Topic = EventNames.Quality,
                Payload = CaptureEventCodec.Serialize(quality, uploaded.EventId),
                AvailableAt = quality.OccurredAt
            });
        }

        await operations.CommitAsync(token);
    }

    public Task RejectAsync(EventPosition position, CancellationToken token) => rejected.RecordAsync(position, token);

    private Task<ActiveSession?> FindActiveSessionAsync(CaptureEvent uploaded, CancellationToken token)
    {
        var tenant = new TenantId(uploaded.TenantId);
        var verification = new VerificationId(uploaded.VerificationId);
        var now = clock.GetUtcNow();
        return database.Sessions.AsNoTracking()
            .Where(session => session.TenantId == tenant && session.Id == verification &&
                session.IsActive && session.ExpiresAt > now && session.CurrentAttempt == uploaded.AttemptNumber)
            .Select(session => new ActiveSession(session.DocumentProfile))
            .SingleOrDefaultAsync(token);
    }

    private sealed record ActiveSession(ScannerDocumentProfile? DocumentProfile);

    private static bool Matches(Capture? capture, CaptureEvent uploaded) =>
        capture is
        {
            Snapshot: not null, Side: CaptureSide.FRONT or CaptureSide.BACK,
            Status: CaptureStatus.UPLOADED or CaptureStatus.PROCESSING
        } &&
        capture.VerificationId == uploaded.VerificationId && capture.BlobId == uploaded.BlobId &&
        capture.AttemptNumber == uploaded.AttemptNumber && capture.CorrelationId == uploaded.CorrelationId;

    private static Guid QualityEventId(Guid source) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes($"capture-quality:{source:N}")).AsSpan(0, 16));
}
