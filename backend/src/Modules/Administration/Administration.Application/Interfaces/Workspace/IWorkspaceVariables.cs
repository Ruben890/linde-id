using Administration.Application.DTOs.Workspace;
using Administration.Application.Enums;
using Commons.Application.DTOs.Results;

namespace Administration.Application.Interfaces.Workspace;

public interface IWorkspaceVariables
{
    Task<Result<string[]>> ListAsync(Guid actor, bool administrator, Guid environment, CancellationToken ct);

    Task<Result<bool>> WriteAsync(Guid actor, bool administrator, Guid environment, WorkspaceVariableRequest request,
        CancellationToken ct);

    Task<Result<string>> RevealAsync(Guid actor, bool administrator, Guid environment, string name,
        WorkspacePermission action, Guid correlation, CancellationToken ct);
}
