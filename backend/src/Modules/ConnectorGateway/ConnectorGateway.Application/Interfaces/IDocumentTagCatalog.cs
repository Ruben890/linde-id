using LindeId.Connector.Contracts.Http.Documents;

namespace ConnectorGateway.Application.Interfaces;

public interface IDocumentTagCatalog
{
    Task<IReadOnlyList<DocumentTagDefinition>> FindActiveAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken);
}
