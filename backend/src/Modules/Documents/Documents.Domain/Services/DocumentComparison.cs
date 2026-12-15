using Documents.Domain.Enums;
using Documents.Domain.ValueObjects;

namespace Documents.Domain.Services;

public static class DocumentComparison
{
    public static DocumentValidationOutcome Compare(DocumentEvidence scanned, DocumentEvidence source, bool exists,
        bool firstGivenNameOnly = false)
    {
        if (!exists || string.IsNullOrWhiteSpace(scanned.Number) || string.IsNullOrWhiteSpace(source.Number) ||
            scanned.Country.Length != 3 || source.Country.Length != 3 || scanned.Kind == DocumentKind.Unknown ||
            source.Kind == DocumentKind.Unknown || scanned.Kind != source.Kind ||
            Normalize(scanned.Number) != Normalize(source.Number) || Normalize(scanned.Country) != Normalize(source.Country) ||
            !NamesMatch(scanned, source, firstGivenNameOnly) ||
            Different(scanned.DateOfBirth, source.DateOfBirth) || Different(scanned.IssuedAt, source.IssuedAt) ||
            Different(scanned.ExpiresAt, source.ExpiresAt))
        {
            return DocumentValidationOutcome.NotValid;
        }
        return DocumentValidationOutcome.VerifiedAgainstSource;
    }

    private static bool NamesMatch(DocumentEvidence scanned, DocumentEvidence source, bool firstGivenNameOnly)
    {
        if (!firstGivenNameOnly)
        {
            return !Different(scanned.GivenNames, source.GivenNames) && !Different(scanned.FamilyNames, source.FamilyNames);
        }

        var scannedGiven = FirstName(scanned.GivenNames);
        var sourceGiven = FirstName(source.GivenNames);
        return scannedGiven is not null && sourceGiven is not null &&
            !string.IsNullOrWhiteSpace(scanned.FamilyNames) && !string.IsNullOrWhiteSpace(source.FamilyNames) &&
            string.Equals(scannedGiven, sourceGiven, StringComparison.OrdinalIgnoreCase) &&
            !Different(scanned.FamilyNames, source.FamilyNames);
    }

    private static string? FirstName(string? names) =>
        names?.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

    private static string Normalize(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    private static bool Different(string? left, string? right) =>
        !string.IsNullOrWhiteSpace(left) && !string.IsNullOrWhiteSpace(right) && Normalize(left) != Normalize(right);

    private static bool Different(DateOnly? left, DateOnly? right) => left.HasValue && right.HasValue && left != right;
}
