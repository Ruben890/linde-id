using Administration.Application.DTOs.Workspace;
using Administration.Application.Interfaces.Workspace;
using Administration.Infrastructure.Persistence.Contexts;
using Commons.Application.DTOs.Results;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Net;
using Administration.Application.Enums;
using Administration.Infrastructure.Persistence.Entities;
using FluentValidation;

namespace Administration.Infrastructure.Services;

public sealed class WorkspaceRoleCommands(AdministrationDbContext database, IValidator<WorkspaceRoleRequest> roleValidator) : IWorkspaceRoleCommands
{
    public async Task<Result<Guid>> CreateRoleAsync(WorkspaceRoleRequest request, CancellationToken ct)
    {
        await roleValidator.ValidateAndThrowAsync(request, ct);
        var role = new WorkspaceRole(Guid.NewGuid(), request.Name.Trim(), (WorkspacePermission)request.Permissions, request.DefaultEnvironment);
        database.WorkspaceRoles.Add(role);
        return await SaveAsync(role.Id, ct);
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
