using System.Globalization;
using Commons.Contracts.Connector.V1;
using Documents.Domain.Enums;
using Documents.Domain.Services;
using Documents.Domain.ValueObjects;

namespace ConnectorGateway.Infrastructure.Delivery.Mapping;

internal static class IssuerComparison
{
    public static DocumentVerificationStatus Compare(DocumentScanned scanned, DocumentIssuerAttestation? attestation)
    {
        if (attestation is null)
        {
            return DocumentVerificationStatus.NotEvaluated;
        }
        if (attestation.Status == ValidationStatus.Unavailable)
        {
            return DocumentVerificationStatus.Unavailable;
        }
        if (attestation.CalculateSize() > 16384 || string.IsNullOrWhiteSpace(attestation.Source) ||
            attestation.Source.Length > 128 || attestation.DocumentNumber.Length > 64 ||
            attestation.Status != ValidationStatus.Verified || !ValidDates(attestation.Identity) || !ValidDates(scanned.Identity))
        {
            return DocumentVerificationStatus.NotValid;
        }
        var firstGivenNameOnly = scanned.GivenNamesTruncated && scanned.DocumentType == DocumentType.NationalId;
        var result = DocumentComparison.Compare(Evidence(scanned.DocumentNumber, scanned.IssuingCountryAlpha3,
            scanned.DocumentType, scanned.Identity), Evidence(attestation.DocumentNumber, attestation.IssuingCountryAlpha3,
            attestation.DocumentType, attestation.Identity), exists: true, firstGivenNameOnly: firstGivenNameOnly);
        return result == DocumentValidationOutcome.VerifiedAgainstSource
            ? DocumentVerificationStatus.VerifiedAgainstSource : DocumentVerificationStatus.NotValid;
    }

    private static DocumentEvidence Evidence(string number, string country, DocumentType type, IdentityRecord? identity) => new()
    {
        Number = number,
        Country = country,
        Kind = type switch
        {
            DocumentType.Passport => DocumentKind.Passport,
            DocumentType.NationalId => DocumentKind.NationalId,
            _ => DocumentKind.Unknown
        },
        GivenNames = identity?.GivenNames,
        FamilyNames = identity?.FamilyNames,
        DateOfBirth = Date(identity?.DateOfBirthIso),
        IssuedAt = Date(identity?.DocumentIssuedAtIso),
        ExpiresAt = Date(identity?.DocumentExpiresAtIso)
    };

    private static DateOnly? Date(string? value) => DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
        DateTimeStyles.None, out var parsed) ? parsed : null;

    private static bool ValidDates(IdentityRecord? identity) => identity is null ||
        new[] { identity.DateOfBirthIso, identity.DocumentIssuedAtIso, identity.DocumentExpiresAtIso }.All(value =>
            string.IsNullOrEmpty(value) || Date(value).HasValue);
}
