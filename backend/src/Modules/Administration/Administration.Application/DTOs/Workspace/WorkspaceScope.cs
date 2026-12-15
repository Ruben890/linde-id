namespace Administration.Application.DTOs.Workspace;

public sealed record WorkspaceScope(string CompanyName, IReadOnlyList<WorkspaceEnvironmentSummary> Environments);
