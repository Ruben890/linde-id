using Administration.Application.DTOs.Workspace;
using Administration.Application.Interfaces.Workspace;
using Administration.Infrastructure.Persistence.Contexts;
using Commons.Application.DTOs.Results;
using Commons.Application.Interfaces.Security;
using Microsoft.EntityFrameworkCore;

namespace Administration.Infrastructure.Services;

public sealed class WorkspaceMembershipQueries(AdministrationDbContext database, ISecretCipher cipher) : IWorkspaceMembershipCatalog
{
    public async Task<Result<WorkspaceMembershipCatalog>> CatalogAsync(CancellationToken ct)
    {
        var roles = await database.WorkspaceRoles.AsNoTracking().OrderBy(row => row.Name).Take(200)
            .Select(row => new WorkspaceRoleSummary(row.Id, row.Name, (int)row.Permissions, row.DefaultEnvironment)).ToListAsync(ct);
        var accounts = await database.Administrators.AsNoTracking().Where(row => row.IsManagedUser)
            .OrderBy(row => row.Id).Take(200).Select(row => new { row.Id, row.LoginHash, row.ProtectedUsername }).ToListAsync(ct);
        var users = accounts.Select(row => new WorkspaceUserSummary(row.Id, cipher.Decrypt(row.ProtectedUsername, "account:" + row.LoginHash))).ToArray();
        var grants = await database.WorkspaceGrants.AsNoTracking().OrderBy(row => row.UserId)
            .ThenBy(row => row.EnvironmentId).Take(1000)
            .Select(row => new WorkspaceGrantSummary(row.UserId, row.EnvironmentId, row.RoleId)).ToListAsync(ct);
        return Result<WorkspaceMembershipCatalog>.Success(new(roles, users, grants));
    }
}
