using Administration.Application.DTOs.Workspace;
using Administration.Application.Interfaces.Workspace;
using Administration.Application.Enums;
using Administration.Infrastructure.Persistence.Contexts;
using Company.Domain.Entities;
using Commons.Application.Interfaces.Security;
using Commons.Application.DTOs.Results;
using Microsoft.EntityFrameworkCore;

namespace Administration.Infrastructure.Services;

public sealed class WorkspaceAccess(AdministrationDbContext database, ISecretCipher cipher) : IWorkspaceAccess
{
    private IQueryable<CompanyAccount> Environments(Guid actor, bool administrator)
    {
        var accounts = database.Accounts.AsNoTracking();
        return administrator ? accounts : accounts.Where(account => account.IsEnabled &&
            database.WorkspaceGrants.Any(grant => grant.EnvironmentId == account.Id && grant.UserId == actor));
    }

    public async Task<Result<WorkspaceScope>> ListAsync(Guid actor, bool administrator, string name, CancellationToken ct)
    {
        var rows = await Environments(actor, administrator).OrderBy(row => row.AppId)
            .ThenBy(row => row.Environment).Select(row => new
            {
                row.Id,
                row.AppId,
                row.Environment,
                ProtectedName = database.Companies.Where(profile => profile.TenantId == row.AppId)
                    .Select(profile => profile.ProtectedName).FirstOrDefault()
            }).Take(250).ToListAsync(ct);
        var environments = rows.Select(row => new WorkspaceEnvironmentSummary(row.Id, row.AppId, row.Environment,
            row.ProtectedName is null ? row.AppId.ToString() : cipher.Decrypt(row.ProtectedName, $"company:{row.AppId}"))).ToArray();
        return Result<WorkspaceScope>.Success(new(name, environments));
    }

    public async Task<WorkspacePermission> PermissionsAsync(Guid actor, bool administrator, Guid environmentId,
        CancellationToken ct)
    {
        if (!await Environments(actor, administrator).AnyAsync(row => row.Id == environmentId, ct))
        {
            return WorkspacePermission.None;
        }

        if (administrator)
        {
            return WorkspacePermission.AllVariables;
        }

        return await (from grant in database.WorkspaceGrants.AsNoTracking()
                      join role in database.WorkspaceRoles.AsNoTracking() on grant.RoleId equals role.Id
                      where grant.UserId == actor && grant.EnvironmentId == environmentId
                      select role.Permissions).SingleOrDefaultAsync(ct);
    }
}
