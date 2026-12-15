using Company.Domain.Enums;

namespace Administration.Application.DTOs.Workspace;

public sealed record WorkspaceEnvironmentSummary(Guid Id, Guid AppId, DeploymentEnvironment Environment, string Name);
