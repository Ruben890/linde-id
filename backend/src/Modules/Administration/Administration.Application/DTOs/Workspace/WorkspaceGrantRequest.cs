namespace Administration.Application.DTOs.Workspace;

public sealed record WorkspaceGrantRequest(Guid UserId, Guid RoleId, Guid AppId, Guid? EnvironmentId);
