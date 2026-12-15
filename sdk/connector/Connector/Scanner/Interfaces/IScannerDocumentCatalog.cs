using LindeId.Connector.Contracts.Http.Documents;

namespace LindeId.Connector.Scanner.Interfaces;

/// <summary>Proporciona la selección empresarial ya resuelta contra el catálogo de la plataforma.</summary>
public interface IScannerDocumentCatalog
{
    /// <summary>Retorna tags habilitados con sus metadatos. Null indica que aún no se ha resuelto el catálogo.</summary>
    IReadOnlyList<DocumentTagDefinition>? GetSupportedDocuments();
}
