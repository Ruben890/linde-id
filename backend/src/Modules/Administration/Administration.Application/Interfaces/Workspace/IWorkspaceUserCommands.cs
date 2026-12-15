using Administration.Application.DTOs.Workspace;
using Commons.Application.DTOs.Results;

namespace Administration.Application.Interfaces.Workspace;

public interface IWorkspaceUserCommands
{
    Task<Result<Guid>> CreateUserAsync(WorkspaceUserRequest request, CancellationToken ct);
}
