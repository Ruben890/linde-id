using Commons.Application.DTOs.Results;
using ConnectorGateway.Application.DTOs.Catalog;
using ConnectorGateway.Domain.Enums;

namespace ConnectorGateway.Application.Interfaces;

public interface IAppDocumentPolicyStore
{
    Task<Result<AppDocumentPolicySettings>> GetAsync(Guid tenantId, CancellationToken cancellationToken);

    Task<Result<AppDocumentPolicySettings>> SaveAsync(Guid tenantId, AppDocumentPolicySettings settings,
        CancellationToken cancellationToken);

    Task<bool> AllowsAsync(Guid tenantId, string country, CatalogDocumentKind? kind, string? tag,
        CancellationToken cancellationToken);
}
