namespace Administration.Infrastructure.Persistence.Entities;

public sealed class WorkspaceGrant
{
    public Guid UserId { get; init; }
    public Guid EnvironmentId { get; init; }
    public Guid RoleId { get; set; }
}
