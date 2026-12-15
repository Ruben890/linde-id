using LindeId.Connector.Documents.DTOs;

namespace LindeId.Connector.Abstractions;

/// <summary>Observador empresarial de documentos extraídos y política de aceptación.</summary>
public interface IDocumentScannedObserver
{
    /// <summary>Recibe documento, resultado de aceptación y cancelación. La empresa decide su tratamiento autorizado.</summary>
    Task OnDocumentScannedAsync(DocumentScannedEvent document, LindeId.Connector.Documents.Policies.DTOs.DocumentAcceptanceResult acceptance, CancellationToken cancellationToken);
}
