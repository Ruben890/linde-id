using LindeId.Connector.Documents.DTOs;
using LindeId.Connector.Documents.Policies.DTOs;

namespace LindeId.Connector.Abstractions;

/// <summary>Puerto para reglas empresariales de tipo, diseño y vigencia.</summary>
public interface IDocumentAcceptancePolicy
{
    /// <summary>Recibe DocumentScannedEvent y cancelación; devuelve decisión y motivo tipados sin modificar OCR.</summary>
    ValueTask<DocumentAcceptanceResult> EvaluateAsync(DocumentScannedEvent document, CancellationToken cancellationToken);
}
