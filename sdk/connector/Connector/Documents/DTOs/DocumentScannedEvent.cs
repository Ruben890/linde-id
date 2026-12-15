using Commons.Contracts.Connector.V1;

namespace LindeId.Connector.Documents.DTOs;

/// <summary>Datos OCR transitorios recibidos por el Observer. No registrar su contenido.</summary>
public sealed class DocumentScannedEvent
{
    /// <summary>UUID del evento para correlación y deduplicación.</summary>
    public required Guid EventId { get; init; }

    /// <summary>UUID de la empresa aislada en la plataforma; nombre de contrato conservado.</summary>
    public required Guid TenantId { get; init; }

    /// <summary>UUID de la sesión de verificación.</summary>
    public required Guid VerificationId { get; init; }

    /// <summary>UUID de correlación técnica, sin datos del titular.</summary>
    public required Guid CorrelationId { get; init; }

    /// <summary>UUID opaco de la captura.</summary>
    public required Guid CaptureId { get; init; }

    /// <summary>Número de intento de la sesión, comenzando en 1.</summary>
    public required uint AttemptNumber { get; init; }

    /// <summary>País emisor en código ISO alfa-3.</summary>
    public required string IssuingCountryAlpha3 { get; init; }

    /// <summary>Tipo documental del contrato versionado.</summary>
    public required DocumentType DocumentType { get; init; }

    /// <summary>Tags detectados; una colección vacía representa clasificación desconocida.</summary>
    public IReadOnlyList<ValueObjects.DocumentTagId> Tags { get; init; } = [];

    /// <summary>Versión del diseño detectado, si existe evidencia.</summary>
    public string? LayoutVersion { get; init; }

    /// <summary>Datos OCR en memoria; no persistir ni registrar su contenido.</summary>
    public required ScannedIdentity Identity { get; init; }

    /// <summary>Versión del extractor que produjo el evento.</summary>
    public required string ExtractionVersion { get; init; }

    /// <summary>Instante UTC del evento.</summary>
    public required DateTimeOffset OccurredAt { get; init; }
}
