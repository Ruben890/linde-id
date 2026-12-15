using Administration.Application.DTOs.Workspace;
using Administration.Application.Enums;
using Commons.Application.DTOs.Results;

namespace Administration.Application.Interfaces.Workspace;

public interface IWorkspaceAccess
{
    Task<Result<WorkspaceScope>> ListAsync(Guid actor, bool administrator, string name, CancellationToken ct);

    Task<WorkspacePermission> PermissionsAsync(Guid actor, bool administrator, Guid environmentId,
        CancellationToken ct);
}
