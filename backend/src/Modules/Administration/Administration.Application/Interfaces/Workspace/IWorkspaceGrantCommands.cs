using Administration.Application.DTOs.Workspace;
using Commons.Application.DTOs.Results;

namespace Administration.Application.Interfaces.Workspace;

public interface IWorkspaceGrantCommands
{
    Task<Result<Guid>> GrantAsync(WorkspaceGrantRequest request, CancellationToken ct);

    Task<Result<bool>> RevokeAsync(Guid userId, Guid environmentId, CancellationToken ct);
}
