using Administration.Application.Enums;
using Company.Domain.Enums;

namespace Administration.Infrastructure.Persistence.Entities;

public sealed record WorkspaceRole(Guid Id, string Name, WorkspacePermission Permissions, DeploymentEnvironment? DefaultEnvironment);
