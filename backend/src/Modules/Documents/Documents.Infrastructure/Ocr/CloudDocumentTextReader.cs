using System.Security.Cryptography;
using Commons.Contracts.Documents.Enums;
using Commons.Infrastructure.Observability.Diagnostics;
using Commons.Infrastructure.Ocr.Interfaces;
using Documents.Application.DTOs.Documents;
using Documents.Application.Interfaces;
using Documents.Infrastructure.Configuration.Options;
using Documents.Infrastructure.Ocr.Recognition;
using Documents.Infrastructure.Ocr.Interfaces;
using Microsoft.Extensions.Logging;
using SkiaSharp;

namespace Documents.Infrastructure.Ocr;

internal sealed class CloudDocumentTextReader(IOcrLayoutReader provider, DocumentProcessingOptions options,
    ILoggerFactory loggers, CloudOcrTextAssembler assembler, IEnumerable<IOcrLayoutProfile> layoutProfiles) : IDocumentTextReader
{
    private const int MaximumInlineBytes = 5 * 1024 * 1024;
    private readonly ILogger logger = loggers.CreateLogger(PlatformDiagnostics.SourceName);

    public async Task<DocumentTextReadResult> ReadAsync(ReadOnlyMemory<byte> image, DocumentInput input, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (image.Length == 0 || image.Length > Math.Min(MaximumInlineBytes, options.MaximumImageBytes))
        {
            return new(string.Empty, DocumentFailureReason.DOCUMENT_UNREADABLE);
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(options.OcrTimeoutSeconds));
        var bytes = image.ToArray();
        try
        {
            ValidateImage(bytes);
            logger.LogInformation("ocr.operation primary_started {ocr.provider}", "AwsTextract");
            var lines = await provider.ReadLayoutAsync(bytes, deadline.Token);
            var text = await assembler.ReadAsync(lines, provider, bytes, deadline.Token, cancellationToken, input.ExpectedKind, logger, input.Event);
            if (text is null || lines is null)
            {
                logger.LogInformation("ocr.operation primary_unavailable {ocr.provider}", "AwsTextract");
                return new(string.Empty, DocumentFailureReason.VALIDATION_UNAVAILABLE);
            }

            logger.LogInformation("ocr.operation primary_finished {ocr.provider}", "AwsTextract");
            var matches = layoutProfiles.Select(profile => profile.Recognize(text, lines, input, logger))
                .OfType<DocumentTextReadResult>().Take(2).ToArray();
            var result = matches.Length == 1 ? matches[0] : new DocumentTextReadResult(text);
            return result.Text.Length <= 16384
                ? result
                : new(string.Empty, DocumentFailureReason.DOCUMENT_UNREADABLE);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("ocr.operation primary_timed_out {ocr.provider}", "AwsTextract");
            return new(string.Empty, DocumentFailureReason.VALIDATION_UNAVAILABLE);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    private static void ValidateImage(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        using var codec = SKCodec.Create(stream);
        if (codec?.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png))
        {
            throw new InvalidDataException("OCR requires a valid JPEG or PNG image.");
        }
    }
}
