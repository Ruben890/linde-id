using Commons.Contracts.Connector.V1;
using LindeId.Connector.Documents.DTOs;

namespace LindeId.Connector.Documents.Interfaces;

/// <summary>Puerto de coordinación entre adaptador y mapper del emisor.</summary>
public interface IDocumentIssuerBinding
{
    /// <summary>Recibe la consulta tipada y CancellationToken; devuelve la respuesta o atestación sin registrarla.</summary>
    Task<DocumentIssuerAttestation> QueryAsync(DocumentScannedEvent document, CancellationToken cancellationToken);
}
