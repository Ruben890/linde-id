using LindeId.Connector.Documents.DTOs;

namespace LindeId.Connector.Documents.Interfaces;

/// <summary>Consulta una fuente empresarial a partir del documento extraído, sin persistencia en la plataforma.</summary>
public interface IDocumentIssuerAdapter<TResponse>
{
    /// <summary>Recibe la consulta tipada y CancellationToken; devuelve la respuesta o atestación sin registrarla.</summary>
    Task<TResponse> QueryAsync(DocumentScannedEvent document, CancellationToken cancellationToken);
}
