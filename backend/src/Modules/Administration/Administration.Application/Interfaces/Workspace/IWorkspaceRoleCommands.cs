using Administration.Application.DTOs.Workspace;
using Commons.Application.DTOs.Results;

namespace Administration.Application.Interfaces.Workspace;

public interface IWorkspaceRoleCommands
{
    Task<Result<Guid>> CreateRoleAsync(WorkspaceRoleRequest request, CancellationToken ct);
}
