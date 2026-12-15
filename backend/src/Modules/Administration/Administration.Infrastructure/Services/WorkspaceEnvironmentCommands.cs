using Administration.Application.Interfaces.Workspace;
using Administration.Infrastructure.Persistence.Contexts;
using Commons.Application.DTOs.Results;
using Company.Domain.Entities;
using Company.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Net;

namespace Administration.Infrastructure.Services;

public sealed class WorkspaceEnvironmentCommands(AdministrationDbContext database) : IWorkspaceEnvironmentCommands
{
    public async Task<Result<Guid>> CreateEnvironmentAsync(Guid appId, DeploymentEnvironment environment, CancellationToken ct)
    {
        if (!Enum.IsDefined(environment))
        {
            return Result<Guid>.Failure(HttpStatusCode.BadRequest, "WORKSPACE_INVALID_ENVIRONMENT");
        }

        var root = await database.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.Id == appId && row.AppId == appId, ct);
        if (root is null)
        {
            return Result<Guid>.Failure(HttpStatusCode.NotFound, "WORKSPACE_APP_NOT_FOUND");
        }

        var existing = await database.Accounts.AsNoTracking().Where(row => row.AppId == appId && row.Environment == environment)
            .Select(row => (Guid?)row.Id).SingleOrDefaultAsync(ct);
        if (existing.HasValue)
        {
            return Result<Guid>.Success(existing.Value);
        }

        var target = CompanyAccount.CreateEnvironment(root.AppId, root.Lifetime, environment);
        database.Accounts.Add(target);
        try
        {
            await database.SaveChangesAsync(ct);
            return Result<Guid>.Success(target.Id);
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Result<Guid>.Failure(HttpStatusCode.Conflict, "WORKSPACE_CONFLICT");
        }
    }
}
