using Company.Domain.Enums;
using Commons.Application.DTOs.Results;

namespace Administration.Application.Interfaces.Workspace;

public interface IWorkspaceEnvironmentCommands
{
    Task<Result<Guid>> CreateEnvironmentAsync(Guid appId, DeploymentEnvironment environment, CancellationToken ct);
}
