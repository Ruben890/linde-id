using Commons.Infrastructure.Observability.Diagnostics;
using Commons.Application.Storage;
using Documents.Application.DTOs.Documents;
using Documents.Application.Interfaces;
using Documents.Infrastructure.Configuration.Options;
using Microsoft.Extensions.Logging;

namespace Documents.Infrastructure.Ocr;

internal sealed class DocumentTagRecorder(DocumentStorageOptions storage, ILoggerFactory loggers,
    ICaptureObjectStorage storageObjects) : IDocumentTagRecorder
{
    private readonly ILogger logger = loggers.CreateLogger(PlatformDiagnostics.SourceName);

    public async Task RecordAsync(DocumentInput capture, string tag, CancellationToken cancellationToken)
    {
        var side = capture.Side.ToString().ToLowerInvariant();
        var storageResult = "not_applicable";
        if (capture.Snapshot == storageObjects.SnapshotVersion)
        {
            try
            {
                await storageObjects.TagSnapshotAsync(storage.Container, capture.Event.BlobId, side, tag, cancellationToken);
                storageResult = "saved";
            }
            catch (Exception error) when (error is IOException or OperationCanceledException &&
                !cancellationToken.IsCancellationRequested)
            {
                storageResult = "unavailable";
            }
        }

        var work = capture.Event;
        logger.LogInformation(
            "ocr.operation {ocr.event} {ocr.provider} {document.side} {verification.id} {capture.id} {correlation.id} {tenant.id} {document.tag} {document.tag_storage}",
            "primary.layout", "AwsTextract", side, work.VerificationId.ToString("D"), work.CaptureId.ToString("D"),
            work.CorrelationId.ToString("D"), work.TenantId.ToString("D"), tag, storageResult);
    }
}
