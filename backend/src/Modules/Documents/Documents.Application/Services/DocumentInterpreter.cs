using Commons.Contracts.Documents.Enums;
using Documents.Application.DTOs.Documents;
using Documents.Application.Interfaces;
using Documents.Domain.Enums;

namespace Documents.Application.Services;

public sealed class DocumentInterpreter(IEnumerable<IDocumentTextProfile> profiles) : IDocumentInterpreter
{
    public ExtractedDocument Interpret(string text)
    {
        if (text.Length > 16384)
        {
            return new();
        }
        ExtractedDocument? result = null;
        ExtractedDocument? issuerReview = null;
        DocumentFailureReason? reason = null;
        foreach (var profile in profiles)
        {
            var candidate = profile.Interpret(text);
            if (candidate.Status is not (ExtractionStatus.CoherentMrz or ExtractionStatus.CoherentText))
            {
                if (candidate.RequiresIssuerReviewForCompositeMismatch)
                {
                    if (result is not null || issuerReview is not null)
                    {
                        return new() { Reason = DocumentFailureReason.DOCUMENT_AMBIGUOUS };
                    }
                    issuerReview = candidate;
                }
                reason ??= candidate.Reason;
                continue;
            }
            // Ambiguous profiles or a combined two-sided image must not pick arbitrary evidence.
            if (result is not null || issuerReview is not null)
            {
                return new() { Reason = DocumentFailureReason.DOCUMENT_AMBIGUOUS };
            }
            result = candidate;
        }
        return result ?? issuerReview ?? new() { Reason = reason ?? DocumentFailureReason.DOCUMENT_UNREADABLE };
    }
}
