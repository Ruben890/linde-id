using Administration.Application.DTOs.Workspace;
using Administration.Application.Interfaces.Workspace;
using Administration.Infrastructure.Persistence.Contexts;
using Commons.Application.DTOs.Results;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Net;
using Auth.Application.Interfaces.Security;
using Auth.Domain.Entities;
using Commons.Application.Interfaces.Security;
using FluentValidation;

namespace Administration.Infrastructure.Services;

public sealed class WorkspaceUserCommands(AdministrationDbContext database, ISecretCipher cipher, IAdminPasswords passwords,
    IValidator<WorkspaceUserRequest> userValidator) : IWorkspaceUserCommands
{
    public async Task<Result<Guid>> CreateUserAsync(WorkspaceUserRequest request, CancellationToken ct)
    {
        await userValidator.ValidateAndThrowAsync(request, ct);
        var username = request.Username.Trim();
        var lookup = cipher.LookupHash(username.ToUpperInvariant(), "login");
        var user = Administrator.Create(lookup, await passwords.HashAsync(request.Password, ct),
            cipher.Encrypt(username, "account:" + lookup), isManagedUser: true);
        database.Administrators.Add(user);
        return await SaveAsync(user.Id, ct);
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
