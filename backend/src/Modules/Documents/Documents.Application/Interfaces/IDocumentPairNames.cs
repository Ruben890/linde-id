using Documents.Application.DTOs.Documents;

namespace Documents.Application.Interfaces;

public interface IDocumentPairNames
{
    string? RestoreTruncatedNames(ExtractedDocument front, ExtractedDocument back,
        bool confirmedLegacyIssuerReview = false);
}
