using Commons.Contracts.Documents.Enums;
using Documents.Infrastructure.Configuration.Options;
using System.Security.Cryptography;
using System.Text;
using Commons.Infrastructure.Persistence.Transactions;
using Commons.Infrastructure.Persistence.Locking;
using Documents.Infrastructure.Persistence.Contexts;
using Documents.Infrastructure.Persistence.Enums;
using Commons.Infrastructure.Messaging.Persistence.Entities;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Commons.Contracts.Events;
using Documents.Application.DTOs.Documents;
using Documents.Application.DTOs.Events;
using Documents.Application.Interfaces;
using Documents.Domain.Enums;
using Commons.Infrastructure.Messaging.Serialization;
using Documents.Infrastructure.Persistence.Entities;

namespace Documents.Infrastructure.Persistence.Repositories;

public sealed class DocumentProcessingRepository(DocumentDbContext database, EfUnitOfWork<DocumentDbContext> operations, PostgresAdvisoryLock<DocumentDbContext> locks,
    TimeProvider clock, DocumentProcessingOptions options) : IDocumentProcessingRepository
{
    public async Task<DocumentInput?> TryStartAsync(DocumentWorkItem message, CancellationToken token)
    {
        ValidateEnvelope(message, DocumentEventTypes.Uploaded);
        await operations.BeginAsync(token);
        await locks.AcquireAsync(message.TenantId, $"document:{message.EventId:N}", token);
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message, EventJson.Options))));
        var row = await FindAsync(message, token);
        if (row is not null)
        {
            if (row.Fingerprint != fingerprint)
            {
                throw new ArgumentException("Event identity conflict.");
            }
            if (row.CompletedAt is null)
            {
                if (clock.GetUtcNow() - row.StartedAt < TimeSpan.FromSeconds(options.ProcessingLeaseSeconds))
                {
                    var remaining = row.StartedAt.AddSeconds(options.ProcessingLeaseSeconds) - clock.GetUtcNow();
                    await operations.CommitAsync(token);
                    if (remaining > TimeSpan.Zero)
                    {
                        await Task.Delay(remaining, token);
                    }
                    database.ChangeTracker.Clear();
                    return await TryStartAsync(message, token);
                }
                // The process may have died after delivery. Never reconstruct and redeliver personal data.
                Complete(row, message, ExtractionStatus.Failed, DocumentDeliveryStatus.NotDelivered);
            }
            await operations.CommitAsync(token);
            return null;
        }
        var capture = await database.Set<CaptureAccess>().AsNoTracking().SingleOrDefaultAsync(value =>
            value.TenantId == message.TenantId && value.Id == message.CaptureId, token);
        if (capture is null || capture.BlobId != message.BlobId || capture.VerificationId != message.VerificationId ||
            capture.AttemptNumber != message.AttemptNumber || capture.CorrelationId != message.CorrelationId)
        {
            throw new ArgumentException("Event allocation mismatch.");
        }
        row = new DocumentProcessingRow
        {
            TenantId = message.TenantId,
            EventId = message.EventId,
            VerificationId = message.VerificationId,
            CaptureId = message.CaptureId,
            AttemptNumber = message.AttemptNumber,
            StartedAt = clock.GetUtcNow(),
            Fingerprint = fingerprint
        };
        database.Add(row);
        if (capture.Side == StoredCaptureSide.FACE || capture.Snapshot is null || !await IsCurrentAsync(message, token))
        {
            Complete(row, message, ExtractionStatus.Cancelled, DocumentDeliveryStatus.Cancelled);
            await operations.CommitAsync(token);
            return null;
        }
        await operations.CommitAsync(token);
        var session = await database.Sessions.AsNoTracking().SingleAsync(value => value.TenantId == message.TenantId &&
            value.Id == message.VerificationId, token);
        return new DocumentInput(message, capture.Snapshot, capture.Length, capture.Sha256,
            capture.Side == StoredCaptureSide.FRONT ? DocumentSide.Front : DocumentSide.Back,
            session.DocumentProfile == StoredDocumentProfile.PASSPORT ? DocumentKind.Passport : DocumentKind.NationalId,
            session.DocumentNumberHash);
    }

    public async Task<DocumentInput?> FindFrontAsync(DocumentWorkItem message, CancellationToken token)
    {
        var capture = await database.Set<CaptureAccess>().AsNoTracking()
            .Where(value => value.TenantId == message.TenantId && value.VerificationId == message.VerificationId &&
                value.AttemptNumber == message.AttemptNumber && value.Side == StoredCaptureSide.FRONT &&
                value.Status == StoredCaptureStatus.ACCEPTED && value.Snapshot != null)
            .OrderByDescending(value => value.Revision).FirstOrDefaultAsync(token);
        if (capture?.Snapshot is null)
        {
            return null;
        }
        return new DocumentInput(message with
        {
            CaptureId = capture.Id,
            BlobId = capture.BlobId,
            CorrelationId = capture.CorrelationId
        }, capture.Snapshot, capture.Length, capture.Sha256, DocumentSide.Front);
    }

    public async Task<bool> IsCurrentAsync(DocumentWorkItem message, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        return await database.Set<TenantAccess>().AsNoTracking().AnyAsync(tenant => tenant.Id == message.TenantId && tenant.IsEnabled, token) &&
            await database.Sessions.AsNoTracking().AnyAsync(session =>
            session.TenantId == message.TenantId && session.Id == message.VerificationId &&
            session.CurrentAttempt == message.AttemptNumber && session.IsActive && session.ExpiresAt > now, token) &&
            await database.Set<CaptureAccess>().AsNoTracking().AnyAsync(capture => capture.TenantId == message.TenantId &&
                capture.Id == message.CaptureId && capture.AttemptNumber == message.AttemptNumber &&
                (capture.Status == StoredCaptureStatus.UPLOADED || capture.Status == StoredCaptureStatus.PROCESSING || capture.Status == StoredCaptureStatus.ACCEPTED) &&
                !database.Set<CaptureAccess>().Any(newer => newer.TenantId == capture.TenantId &&
                    newer.VerificationId == capture.VerificationId && newer.AttemptNumber == capture.AttemptNumber &&
                    newer.Side == capture.Side && newer.Revision > capture.Revision), token);
    }

    public async Task CompleteAsync(DocumentWorkItem message, ExtractionStatus extraction, DocumentDeliveryStatus delivery,
        CancellationToken token, DocumentValidationOutcome? comparison = null, DocumentFailureReason? reason = null)
    {
        await operations.BeginAsync(token);
        await locks.AcquireAsync(message.TenantId, $"document:{message.EventId:N}", token);
        var row = await FindAsync(message, token) ?? throw new InvalidOperationException("Processing claim missing.");
        if (row.CompletedAt is null)
        {
            if (!await IsCurrentAsync(message, token))
            {
                extraction = ExtractionStatus.Cancelled;
                delivery = DocumentDeliveryStatus.Cancelled;
            }
            row.Reason = extraction == ExtractionStatus.Cancelled ? null : reason;
            row.Comparison = comparison;
            Complete(row, message, extraction, delivery);
        }
        await operations.CommitAsync(token);
    }

    public async Task ValidateAsync(DocumentWorkItem message, CancellationToken token)
    {
        ValidateEnvelope(message, DocumentEventTypes.Extracted);
        await operations.BeginAsync(token);
        await locks.AcquireAsync(message.TenantId, $"document:{message.EventId:N}", token);
        var row = await FindAsync(message, token) ?? throw new ArgumentException("Extraction metadata not available.");
        if (row.CaptureId != message.CaptureId || row.VerificationId != message.VerificationId ||
            row.AttemptNumber != message.AttemptNumber)
        {
            throw new ArgumentException("Extraction allocation mismatch.");
        }
        if (row.CompletedAt is null)
        {
            throw new IOException("Extraction not completed.");
        }
        if (row.Outcome is null)
        {
            row.Outcome = row.Extraction switch
            {
                ExtractionStatus.Cancelled => DocumentValidationOutcome.Cancelled,
                ExtractionStatus.Inconclusive => row.Comparison ?? DocumentValidationOutcome.OcrInconclusive,
                ExtractionStatus.Failed => DocumentValidationOutcome.Unavailable,
                ExtractionStatus.CoherentMrz => row.Comparison ?? DocumentValidationOutcome.IssuerNotVerified,
                ExtractionStatus.CoherentText => row.Comparison ?? DocumentValidationOutcome.IssuerNotVerified,
                _ => throw new InvalidOperationException("Unknown extraction status.")
            };
            if (!await IsCurrentAsync(message, token))
            {
                row.Outcome = DocumentValidationOutcome.Cancelled;
            }
            Append(message with
            {
                EventType = DocumentEventTypes.Validated
            }, row);
        }
        await operations.CommitAsync(token);
    }

    private Task<DocumentProcessingRow?> FindAsync(DocumentWorkItem message, CancellationToken token) =>
        database.Set<DocumentProcessingRow>().SingleOrDefaultAsync(row => row.TenantId == message.TenantId && row.EventId == message.EventId, token);

    private void Complete(DocumentProcessingRow row, DocumentWorkItem message, ExtractionStatus extraction, DocumentDeliveryStatus delivery)
    {
        row.CompletedAt = clock.GetUtcNow();
        row.Extraction = extraction;
        row.Delivery = delivery;
        Append(message with
        {
            EventType = DocumentEventTypes.Extracted
        }, row);
    }

    private void Append(DocumentWorkItem message, DocumentProcessingRow row)
    {
        var id = Guid.NewGuid();
        var occurredAt = clock.GetUtcNow();
        var envelope = new EventEnvelope<DocumentEventPayload>(id, message.EventType, EventEnvelopeJson.Version,
            message.TenantId, message.VerificationId, message.CorrelationId, message.MessageId ?? message.EventId,
            occurredAt, "documents", new(message.CaptureId, message.AttemptNumber, message.BlobId, message.EventId,
                row.Extraction, row.Delivery, row.Outcome, row.Reason), System.Diagnostics.Activity.Current?.Id);
        database.Add(new OutboxRow
        {
            Id = id,
            TenantId = message.TenantId,
            VerificationId = message.VerificationId,
            Topic = message.EventType,
            Payload = EventEnvelopeJson.Serialize(envelope),
            AvailableAt = occurredAt
        });
    }

    private static void ValidateEnvelope(DocumentWorkItem message, string topic)
    {
        if (message.EventId == Guid.Empty || message.TenantId == Guid.Empty || message.VerificationId == Guid.Empty ||
            message.CaptureId == Guid.Empty || message.CorrelationId == Guid.Empty || message.BlobId == Guid.Empty ||
            message.AttemptNumber < 1 || !((message.SchemaVersion == DocumentEventTypes.SchemaVersion && (message.EventType == topic || (topic == DocumentEventTypes.Extracted && message.EventType == DocumentEventTypes.PreviousExtracted))) ||
                (message.SchemaVersion == "1.0" && ((topic == DocumentEventTypes.Uploaded && message.EventType == DocumentEventTypes.LegacyUploaded) ||
                    (topic == DocumentEventTypes.Extracted && message.EventType == DocumentEventTypes.LegacyExtracted)))) ||
            message.OccurredAt == default)
        {
            throw new ArgumentException("Invalid document event envelope.");
        }
    }
}
