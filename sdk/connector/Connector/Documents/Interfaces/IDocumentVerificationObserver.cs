using LindeId.Connector.Documents.DTOs;

namespace LindeId.Connector.Documents.Interfaces;

/// <summary>Observa el resultado de la comparación conservadora.</summary>
public interface IDocumentVerificationObserver
{
    /// <summary>Recibe resultado operativo y cancelación; no recibe ni persiste las imágenes.</summary>
    Task OnDocumentVerifiedAsync(DocumentVerificationResult result, CancellationToken cancellationToken);
}
