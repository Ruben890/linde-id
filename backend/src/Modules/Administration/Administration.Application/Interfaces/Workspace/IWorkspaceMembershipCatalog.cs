using Administration.Application.DTOs.Workspace;
using Commons.Application.DTOs.Results;

namespace Administration.Application.Interfaces.Workspace;

public interface IWorkspaceMembershipCatalog
{
    Task<Result<WorkspaceMembershipCatalog>> CatalogAsync(CancellationToken ct);
}
