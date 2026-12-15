namespace Administration.Application.DTOs.Workspace;

public sealed record WorkspaceMembershipCatalog(IReadOnlyList<WorkspaceRoleSummary> Roles,
    IReadOnlyList<WorkspaceUserSummary> Users, IReadOnlyList<WorkspaceGrantSummary> Grants);
