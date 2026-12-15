using Commons.Contracts.Connector.V1;

namespace LindeId.Connector.Documents.Interfaces;

/// <summary>Convierte TResponse en atestación del emisor; no inventa existencia ni autenticidad.</summary>
public interface IDocumentIssuerMapper<TResponse>
{
    /// <summary>Convierte el DTO recibido al contrato tipado de destino, manteniendo datos ausentes como desconocidos.</summary>
    DocumentIssuerAttestation Map(TResponse response);
}
