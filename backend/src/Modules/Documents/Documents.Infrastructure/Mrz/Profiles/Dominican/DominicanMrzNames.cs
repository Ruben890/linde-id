using Commons.Contracts.Documents.Enums;
using Documents.Application.DTOs.Documents;
using Documents.Application.Interfaces;
using Documents.Domain.Enums;

namespace Documents.Infrastructure.Mrz.Profiles.Dominican;

public sealed class DominicanMrzNames : IDocumentPairNames
{
    private const int Td1NameWidth = 30;

    public string? RestoreTruncatedNames(ExtractedDocument front, ExtractedDocument back,
        bool confirmedLegacyIssuerReview = false)
    {
        var fullNames = front.PrintedNames;
        var mrzNames = back.Names;
        var readableBack = back.Status == ExtractionStatus.CoherentMrz ||
            (confirmedLegacyIssuerReview && back.Status == ExtractionStatus.Inconclusive &&
                back.RequiresIssuerReviewForCompositeMismatch && back.Reason == DocumentFailureReason.MRZ_CHECKSUM_MISMATCH);
        if (front.Country != "DOM" || back.Country != front.Country ||
            front.Kind != DocumentKind.NationalId || back.Kind != front.Kind ||
            front.Side != DocumentSide.Front || back.Side != DocumentSide.Back ||
            front.Status != ExtractionStatus.CoherentText || !readableBack ||
            string.IsNullOrEmpty(front.NationalIdentifier) || front.NationalIdentifier != back.NationalIdentifier ||
            fullNames is null || fullNames.Length <= Td1NameWidth ||
            mrzNames is null || mrzNames.Length != Td1NameWidth || mrzNames[^1] == '<')
        {
            return null;
        }

        var separator = fullNames.IndexOf("<<", StringComparison.Ordinal);
        var firstGivenNameEnd = separator < 1 ? -1 : fullNames.IndexOf('<', separator + 2);
        if (separator < 1 || firstGivenNameEnd <= separator + 2 || firstGivenNameEnd >= Td1NameWidth ||
            !fullNames.AsSpan(0, firstGivenNameEnd + 1).Equals(mrzNames.AsSpan(0, firstGivenNameEnd + 1),
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return fullNames;
    }
}
