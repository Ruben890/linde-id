namespace Administration.Application.DTOs.Workspace;

public sealed record WorkspaceGrantSummary(Guid UserId, Guid EnvironmentId, Guid RoleId);
