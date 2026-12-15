using Commons.Contracts.Documents.Enums;
using Documents.Application.DTOs.Events;
using Documents.Application.DTOs.Documents;
using Documents.Application.Interfaces;
using Documents.Domain.Enums;
using Commons.Application.Interfaces.Security;
using Commons.Contracts.Documents.Formatting;

namespace Documents.Application.Services;

public sealed class DocumentExtractionService(IDocumentProcessingRepository repository, IDocumentImageReader images,
    IDocumentTextReader ocr, IDocumentInterpreter interpreter, IDocumentObservationPublisher publisher, ISecretCipher cipher,
    ICloudOcrDiagnostics? cloudDiagnostics = null, IDocumentTagRecorder? tagRecorder = null,
    IDocumentAcceptancePolicy? acceptancePolicy = null, IEnumerable<IDocumentPairNames>? pairNames = null)
{
    public async Task HandleAsync(DocumentWorkItem message, CancellationToken cancellationToken)
    {
        var input = await repository.TryStartAsync(message, cancellationToken);
        if (input is null)
        {
            return;
        }
        var status = ExtractionStatus.Failed;
        var delivery = DocumentDeliveryStatus.NotAttempted;
        DocumentValidationOutcome? comparison = null;
        DocumentFailureReason? reason = null;
        try
        {
            var (document, layout, legacyBackLayout) = await ReadAsync(input, cancellationToken);
            status = document.Status;
            if (!await repository.IsCurrentAsync(message, cancellationToken))
            {
                status = ExtractionStatus.Cancelled;
                delivery = DocumentDeliveryStatus.Cancelled;
            }
            else
            {
                var issuerReview = legacyBackLayout is not null && document.RequiresIssuerReviewForCompositeMismatch;
                reason = Rejection(input, document, issuerReview);
                string? observedTag = null;
                if (reason is null)
                {
                    var (pairReason, frontTag, restoredNames) = await FrontRejectionAsync(input, document,
                        issuerReview ? legacyBackLayout : null, cancellationToken);
                    reason = pairReason;
                    if (restoredNames is not null)
                    {
                        document = document.WithConfirmedTruncatedNames(restoredNames);
                    }
                    observedTag = input.Side == DocumentSide.Front ? document.FrontTag ?? layout?.Front : frontTag?.Back;
                    if (issuerReview)
                    {
                        observedTag = legacyBackLayout?.Back;
                    }
                }
                if (reason is null && acceptancePolicy is not null &&
                    !await acceptancePolicy.AllowsAsync(input.Event.TenantId, document.Country, document.Kind,
                        observedTag, cancellationToken))
                {
                    reason = DocumentFailureReason.DOCUMENT_TYPE_MISMATCH;
                }
                if (reason is not null)
                {
                    status = ExtractionStatus.Inconclusive;
                    comparison = DocumentValidationOutcome.NotValid;
                }
                else
                {
                    if (!issuerReview && observedTag is not null && tagRecorder is not null)
                    {
                        await tagRecorder.RecordAsync(input, observedTag, cancellationToken);
                    }
                    var observed = await publisher.PublishAsync(input with { ObservedTag = observedTag }, document, cancellationToken);
                    delivery = observed.Delivery;
                    comparison = issuerReview && delivery != DocumentDeliveryStatus.Delivered &&
                        observed.Outcome == DocumentValidationOutcome.VerifiedAgainstSource
                        ? DocumentValidationOutcome.Unavailable : observed.Outcome;
                    if (issuerReview && comparison == DocumentValidationOutcome.VerifiedAgainstSource &&
                        observedTag is not null && tagRecorder is not null)
                    {
                        await tagRecorder.RecordAsync(input, observedTag, cancellationToken);
                    }
                    reason = comparison switch
                    {
                        DocumentValidationOutcome.NotValid => DocumentFailureReason.SOURCE_REJECTED,
                        DocumentValidationOutcome.VerifiedAgainstSource => null,
                        DocumentValidationOutcome.Cancelled => null,
                        _ => DocumentFailureReason.VALIDATION_UNAVAILABLE
                    };
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // Failed extraction/transport is operational unavailability, never an invalid identity.
            status = ExtractionStatus.Failed;
            delivery = DocumentDeliveryStatus.NotDelivered;
            reason = DocumentFailureReason.VALIDATION_UNAVAILABLE;
        }
        await repository.CompleteAsync(message, status, delivery, cancellationToken, comparison, reason);
        cloudDiagnostics?.Completed(input, status, reason, comparison);
    }

    private async Task<(ExtractedDocument Document, DocumentLayoutTags? Layout, DocumentLayoutTags? LegacyBackLayout)> ReadAsync(
        DocumentInput input, CancellationToken token,
        bool reportDiagnostics = true)
    {
        var image = await images.ReadAsync(input, token);
        try
        {
            var read = await ocr.ReadAsync(image, input, token);
            var result = interpreter.Interpret(read.Text);
            if (result.Status == ExtractionStatus.Inconclusive &&
                result.Reason == DocumentFailureReason.DOCUMENT_UNREADABLE && read.FailureReason is not null)
            {
                result = new ExtractedDocument { Reason = read.FailureReason };
            }
            if (input.ExpectedKind == DocumentKind.NationalId && input.Side == DocumentSide.Front &&
                result.Status == ExtractionStatus.Inconclusive &&
                result.Reason is DocumentFailureReason.MRZ_UNREADABLE or DocumentFailureReason.MRZ_CHECKSUM_MISMATCH)
            {
                result = new ExtractedDocument { Reason = DocumentFailureReason.FRONT_UNREADABLE };
            }
            if (reportDiagnostics)
            {
                cloudDiagnostics?.Read(input, read.Text, result.Reason, read.HasLegacyBackLayout);
            }

            return (result, result.Status == ExtractionStatus.CoherentText && result.Side == DocumentSide.Front &&
                result.Kind == DocumentKind.NationalId && !read.HasLegacyBackLayout ? read.Layout : null,
                input.Side == DocumentSide.Back && read.HasLegacyBackLayout ? read.Layout : null);
        }
        finally
        {
            System.Security.Cryptography.CryptographicOperations.ZeroMemory(image);
        }
    }

    private DocumentFailureReason? Rejection(DocumentInput input, ExtractedDocument document, bool issuerReview)
    {
        if (!issuerReview && document.Status is not (ExtractionStatus.CoherentMrz or ExtractionStatus.CoherentText))
        {
            return document.Reason ?? DocumentFailureReason.DOCUMENT_UNREADABLE;
        }
        if (input.ExpectedNumberHash is null)
        {
            return DocumentFailureReason.DOCUMENT_NUMBER_REQUIRED;
        }
        if (document.Kind != input.ExpectedKind)
        {
            return DocumentFailureReason.DOCUMENT_TYPE_MISMATCH;
        }
        if (input.Side == DocumentSide.Unknown || document.Side != input.Side)
        {
            return DocumentFailureReason.DOCUMENT_SIDE_MISMATCH;
        }
        var number = DocumentNumberBinding.Normalize(document.Kind == DocumentKind.Passport
            ? document.DocumentNumber : document.NationalIdentifier ?? document.DocumentNumber);
        if (number is null)
        {
            return DocumentFailureReason.DOCUMENT_NUMBER_UNREADABLE;
        }
        if (!MatchesDeclaredNumber(input, document.Kind, number))
        {
            return DocumentFailureReason.DOCUMENT_NUMBER_MISMATCH;
        }
        return null;
    }

    private bool MatchesDeclaredNumber(DocumentInput input, DocumentKind kind, string number)
    {
        var purpose = DocumentNumberBinding.Purpose(input.Event.TenantId, input.Event.VerificationId);
        if (cipher.LookupHash(number, purpose) == input.ExpectedNumberHash)
        {
            return true;
        }
        // The default UI collects passport digits. Preserve the complete OCR/MRZ
        // number for issuer comparison and existing alphanumeric SDK clients.
        if (kind != DocumentKind.Passport)
        {
            return false;
        }
        var digits = new string(number.Where(char.IsAsciiDigit).ToArray());
        return digits.Length >= 2 && cipher.LookupHash(digits, purpose) == input.ExpectedNumberHash;
    }

    private async Task<(DocumentFailureReason? Reason, DocumentLayoutTags? Layout, string? Names)> FrontRejectionAsync(
        DocumentInput input, ExtractedDocument document, DocumentLayoutTags? reviewLayout, CancellationToken token)
    {
        if (input.Side != DocumentSide.Back)
        {
            return (null, null, null);
        }
        var front = await repository.FindFrontAsync(input.Event, token);
        if (front is null)
        {
            return (DocumentFailureReason.FRONT_CAPTURE_MISSING, null, null);
        }
        if (front.Sha256 == input.Sha256)
        {
            return (DocumentFailureReason.DUPLICATE_CAPTURE, null, null);
        }
        var (other, layout, _) = await ReadAsync(front, token, reportDiagnostics: false);
        if (!await repository.IsCurrentAsync(front.Event, token) || !await repository.IsCurrentAsync(input.Event, token))
        {
            return (DocumentFailureReason.FRONT_CAPTURE_MISSING, null, null);
        }
        if (other.Status is not (ExtractionStatus.CoherentMrz or ExtractionStatus.CoherentText))
        {
            return (DocumentFailureReason.FRONT_UNREADABLE, null, null);
        }
        var matches = reviewLayout is null
            ? DocumentPairValidation.MatchesPair(other, document)
            : (layout is null || layout == reviewLayout) && DocumentPairValidation.MatchesNationalIdFields(other, document);
        if (!matches)
        {
            return (DocumentFailureReason.DOCUMENT_PAIR_MISMATCH, null, null);
        }

        var confirmedLegacyIssuerReview = reviewLayout is not null && layout == reviewLayout;
        var restoredNames = pairNames?.Select(profile =>
                profile.RestoreTruncatedNames(other, document, confirmedLegacyIssuerReview))
            .FirstOrDefault(names => names is not null);
        return (null, layout, restoredNames);
    }
}
