using Commons.Contracts.Documents.Enums;
using Commons.Infrastructure.Observability.Diagnostics;
using Documents.Application.DTOs.Documents;
using Documents.Application.Interfaces;
using Documents.Domain.Enums;
using Documents.Infrastructure.Ocr.Interfaces;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace Documents.Infrastructure.Ocr;

internal sealed class CloudOcrDiagnostics(ILoggerFactory loggers, IEnumerable<IFrontOcrDiagnosticsProfile> profiles) : ICloudOcrDiagnostics
{
    private const int MaximumReportedLines = 20;
    private readonly ILogger logger = loggers.CreateLogger(PlatformDiagnostics.SourceName);

    public void Read(DocumentInput input, string text, DocumentFailureReason? reason, bool hasLegacyBackLayout = false)
    {
        var work = input.Event;
        var side = input.Side.ToString().ToLowerInvariant();
        if (input.Side == DocumentSide.Front && input.ExpectedKind == DocumentKind.NationalId)
        {
            var fields = profiles.Select(profile => InspectFront(profile, text))
                .FirstOrDefault(candidate => candidate.HasValue);
            if (fields is not { } detected)
            {
                return;
            }

            logger.LogInformation(
                "ocr.operation {ocr.event} {ocr.provider} {document.side} {verification.id} {capture.id} {correlation.id} {tenant.id} {document.failure_reason} {ocr.country_header} {ocr.identity_title} {ocr.number} {ocr.birth_date} {ocr.expiry_date}",
                "primary.front_fields", "AwsTextract", side, work.VerificationId.ToString("D"),
                work.CaptureId.ToString("D"), work.CorrelationId.ToString("D"), work.TenantId.ToString("D"),
                reason?.ToString(), detected.Country, detected.Title, detected.Number, detected.BirthDate,
                detected.ExpiryDate);
        }
        else if (input.Side == DocumentSide.Back || input.ExpectedKind == DocumentKind.Passport)
        {
            var candidates = CountMrzCandidates(text);
            var legacyLayoutCandidate = input.Side == DocumentSide.Back && input.ExpectedKind == DocumentKind.NationalId &&
                candidates == 3 && hasLegacyBackLayout && reason == DocumentFailureReason.MRZ_CHECKSUM_MISMATCH;
            logger.LogInformation(
                "ocr.operation {ocr.event} {ocr.provider} {document.side} {verification.id} {capture.id} {correlation.id} {tenant.id} {document.failure_reason} {ocr.mrz_lines} {ocr.legacy_layout_candidate}",
                "primary.mrz_lines", "AwsTextract", side, work.VerificationId.ToString("D"),
                work.CaptureId.ToString("D"), work.CorrelationId.ToString("D"), work.TenantId.ToString("D"),
                reason?.ToString(), candidates, legacyLayoutCandidate);
        }
    }

    public void Completed(DocumentInput input, ExtractionStatus status, DocumentFailureReason? reason,
        DocumentValidationOutcome? outcome = null)
    {
        var work = input.Event;
        logger.LogInformation(
            "ocr.operation {ocr.event} {ocr.provider} {document.side} {verification.id} {capture.id} {correlation.id} {tenant.id} {ocr.result} {document.failure_reason} {document.comparison}",
            "primary.validation", "AwsTextract", input.Side.ToString().ToLowerInvariant(),
            work.VerificationId.ToString("D"), work.CaptureId.ToString("D"), work.CorrelationId.ToString("D"),
            work.TenantId.ToString("D"), status.ToString(), reason?.ToString(), outcome?.ToString());
    }

    internal static int CountMrzCandidates(string text) =>
        text.Split('\n').Where(line => line.Count(character => !char.IsWhiteSpace(character)) is >= 18 and <= 60 &&
            line.Count(character => character == '<') >= 2).Take(MaximumReportedLines).Count();

    private static (bool Country, bool Title, bool Number, bool BirthDate, bool ExpiryDate)? InspectFront(IFrontOcrDiagnosticsProfile profile, string text)
    {
        try
        {
            return profile.InspectFront(text);
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }
}
