using ConnectorGateway.Application.DTOs.Catalog;

namespace ConnectorGateway.Application.Interfaces;

public interface IAdminDocumentCatalog
{
    Task<IReadOnlyList<AdminDocumentTag>> ListAsync(CancellationToken cancellationToken);
    Task<bool> SetEnabledAsync(string id, bool enabled, CancellationToken cancellationToken);
}
