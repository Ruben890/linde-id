using System.Globalization;
using Commons.Contracts.Connector.V1;
using LindeId.Connector.Documents.DTOs;

namespace LindeId.Connector.Documents.Mapping;

/// <summary>Traduce mensajes del transporte al DTO del Observer mediante una ACL.</summary>
public static class DocumentObservationMapper
{
    /// <summary>Convierte el DTO recibido al contrato tipado de destino, manteniendo datos ausentes como desconocidos.</summary>
    public static DocumentScannedEvent Map(DocumentScanned source)
    {
        if (source.CalculateSize() > 32768 || source.AttemptNumber == 0 ||
            source.Identity is null || source.Tags.Count > 32 ||
            source.LayoutVersion.Length > 64 ||
            !Enum.IsDefined(source.DocumentType) || source.IssuingCountryAlpha3.Length != 3 ||
            !source.IssuingCountryAlpha3.All(char.IsAsciiLetterUpper) ||
            string.IsNullOrWhiteSpace(source.ExtractionVersion) || source.ExtractionVersion.Length > 100)
        {
            throw new ArgumentException("Invalid document observation.");
        }

        return new DocumentScannedEvent
        {
            EventId = Identifier(source.EventId),
            TenantId = Identifier(source.TenantId),
            VerificationId = Identifier(source.VerificationId),
            CorrelationId = Identifier(source.CorrelationId),
            CaptureId = Identifier(source.CaptureId),
            AttemptNumber = source.AttemptNumber,
            IssuingCountryAlpha3 = source.IssuingCountryAlpha3,
            DocumentType = source.DocumentType,
            ExtractionVersion = source.ExtractionVersion,
            Tags = Array.AsReadOnly(source.Tags.Select(tag => new ValueObjects.DocumentTagId(tag)).ToArray()),
            LayoutVersion = source.HasLayoutVersion ? source.LayoutVersion : null,
            OccurredAt = DateTimeOffset.FromUnixTimeMilliseconds(source.OccurredAtUnixMs),
            Identity = new ScannedIdentity
            {
                DocumentNumber = source.HasDocumentNumber ? source.DocumentNumber : null,
                GivenNames = source.Identity.HasGivenNames ? source.Identity.GivenNames : null,
                FamilyNames = source.Identity.HasFamilyNames ? source.Identity.FamilyNames : null,
                NationalityAlpha3 = source.Identity.HasNationalityAlpha3 ? source.Identity.NationalityAlpha3 : null,
                DateOfBirth = Date(source.Identity.HasDateOfBirthIso, source.Identity.DateOfBirthIso),
                IssuedAt = Date(source.Identity.HasDocumentIssuedAtIso, source.Identity.DocumentIssuedAtIso),
                ExpiresAt = Date(source.Identity.HasDocumentExpiresAtIso, source.Identity.DocumentExpiresAtIso)
            }
        };
    }

    private static Guid Identifier(string value) => Guid.TryParse(value, out var id) && id != Guid.Empty
        ? id : throw new ArgumentException("Invalid observation identifier.");

    private static DateOnly? Date(bool present, string value) => !present ? null :
        DateOnly.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
