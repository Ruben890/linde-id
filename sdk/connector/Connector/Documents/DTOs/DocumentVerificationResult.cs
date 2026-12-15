using Commons.Contracts.Connector.V1;

namespace LindeId.Connector.Documents.DTOs;

/// <summary>Resultado operativo devuelto para un evento; no incluye datos OCR.</summary>
public sealed record DocumentVerificationResult(Guid EventId, DocumentVerificationStatus Status);
