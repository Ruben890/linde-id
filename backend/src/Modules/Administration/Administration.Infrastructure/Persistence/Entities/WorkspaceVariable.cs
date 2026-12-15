namespace Administration.Infrastructure.Persistence.Entities;

public sealed class WorkspaceVariable
{
    public Guid EnvironmentId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string ProtectedValue { get; set; } = string.Empty;
}
