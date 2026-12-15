using Documents.Application.DTOs.Documents;
using Documents.Domain.Enums;

namespace Documents.Application.Services;

public static class DocumentPairValidation
{
    public static bool MatchesSide(DocumentInput input, ExtractedDocument document) =>
        input.Side != DocumentSide.Unknown && document.Side == input.Side &&
        document.Kind == input.ExpectedKind &&
        document.Status is ExtractionStatus.CoherentMrz or ExtractionStatus.CoherentText;

    public static bool MatchesPair(ExtractedDocument front, ExtractedDocument back) =>
        back.Status == ExtractionStatus.CoherentMrz && MatchesNationalIdFields(front, back);

    internal static bool MatchesNationalIdFields(ExtractedDocument front, ExtractedDocument back) =>
        front.Side == DocumentSide.Front && back.Side == DocumentSide.Back &&
        front.Kind == DocumentKind.NationalId && back.Kind == front.Kind &&
        front.Status == ExtractionStatus.CoherentText &&
        front.Country.Length == 3 && front.Country == back.Country &&
        SameRequired(front.NationalIdentifier, back.NationalIdentifier) &&
        SameRequired(front.BirthDateCode, back.BirthDateCode) &&
        SameRequired(front.ExpiryDateCode, back.ExpiryDateCode);

    private static bool SameRequired(string? left, string? right) =>
        !string.IsNullOrWhiteSpace(left) && !string.IsNullOrWhiteSpace(right) &&
        string.Equals(left, right, StringComparison.Ordinal);
}
