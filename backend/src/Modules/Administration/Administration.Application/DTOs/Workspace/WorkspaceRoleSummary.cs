using Company.Domain.Enums;

namespace Administration.Application.DTOs.Workspace;

public sealed record WorkspaceRoleSummary(Guid Id, string Name, int Permissions, DeploymentEnvironment? DefaultEnvironment);
