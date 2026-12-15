using Administration.Application.DTOs.Workspace;
using Administration.Application.Interfaces.Workspace;
using Administration.Infrastructure.Persistence.Contexts;
using Commons.Application.DTOs.Results;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Net;
using Administration.Infrastructure.Persistence.Entities;

namespace Administration.Infrastructure.Services;

public sealed class WorkspaceGrantCommands(AdministrationDbContext database) : IWorkspaceGrantCommands
{
    public async Task<Result<Guid>> GrantAsync(WorkspaceGrantRequest request, CancellationToken ct)
    {
        var role = await database.WorkspaceRoles.AsNoTracking().SingleOrDefaultAsync(row => row.Id == request.RoleId, ct);
        if (role is null || !await database.Administrators.AnyAsync(row => row.Id == request.UserId && row.IsManagedUser, ct))
        {
            return Result<Guid>.Failure(HttpStatusCode.NotFound, "WORKSPACE_USER_OR_ROLE_NOT_FOUND");
        }

        var candidates = database.Accounts.Where(row => row.AppId == request.AppId);
        var environmentId = request.EnvironmentId;
        if (environmentId.HasValue)
        {
            candidates = candidates.Where(row => row.Id == environmentId);
        }
        else
        {
            candidates = candidates.Where(row => row.Environment == role.DefaultEnvironment);
        }

        var target = await candidates.Select(row => (Guid?)row.Id).SingleOrDefaultAsync(ct);
        if (!target.HasValue)
        {
            return Result<Guid>.Failure(HttpStatusCode.NotFound, "WORKSPACE_ENVIRONMENT_NOT_FOUND");
        }

        var grant = await database.WorkspaceGrants.SingleOrDefaultAsync(row =>
            row.UserId == request.UserId && row.EnvironmentId == target, ct);
        if (grant is null)
        {
            database.WorkspaceGrants.Add(new WorkspaceGrant
            {
                UserId = request.UserId,
                EnvironmentId = target.Value,
                RoleId = role.Id
            });
        }
        else
        {
            grant.RoleId = role.Id;
        }

        return await SaveAsync(target.Value, ct);
    }

    public async Task<Result<bool>> RevokeAsync(Guid userId, Guid environmentId, CancellationToken ct)
    {
        var count = await database.WorkspaceGrants.Where(row =>
            row.UserId == userId && row.EnvironmentId == environmentId).ExecuteDeleteAsync(ct);
        return count == 1 ? Result<bool>.Success(true) : Result<bool>.Failure(HttpStatusCode.NotFound, "WORKSPACE_GRANT_NOT_FOUND");
    }

    private async Task<Result<Guid>> SaveAsync(Guid id, CancellationToken ct)
    {
        try
        {
            await database.SaveChangesAsync(ct);
            return Result<Guid>.Success(id);
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Result<Guid>.Failure(HttpStatusCode.Conflict, "WORKSPACE_CONFLICT");
        }
    }
}
