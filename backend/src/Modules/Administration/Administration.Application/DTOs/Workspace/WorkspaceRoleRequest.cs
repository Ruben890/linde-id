using Company.Domain.Enums;

namespace Administration.Application.DTOs.Workspace;

public sealed record WorkspaceRoleRequest(string Name, int Permissions, DeploymentEnvironment? DefaultEnvironment);
