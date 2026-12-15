using Administration.Application.Interfaces.Workspace;
using Administration.Application.DTOs.Workspace;
using Administration.Application.Enums;
using Administration.Infrastructure.Persistence.Contexts;
using Administration.Infrastructure.Persistence.Entities;
using Commons.Application.DTOs.Results;
using Commons.Application.Interfaces.Security;
using Microsoft.EntityFrameworkCore;
using FluentValidation;
using Npgsql;
using System.Net;

namespace Administration.Infrastructure.Services;

public sealed class WorkspaceVariables(AdministrationDbContext database, IWorkspaceAccess access, ISecretCipher cipher,
    TimeProvider clock, IValidator<WorkspaceVariableRequest> writeValidator, IValidator<WorkspaceVariableReveal> revealValidator) : IWorkspaceVariables
{
    public async Task<Result<string[]>> ListAsync(Guid actor, bool administrator, Guid environment, CancellationToken ct)
    {
        if (!await Allows(actor, administrator, environment, WorkspacePermission.ListVariables, ct))
        {
            return Denied<string[]>();
        }

        var keys = await database.WorkspaceVariables.AsNoTracking().Where(row => row.EnvironmentId == environment)
            .OrderBy(row => row.Name).Select(row => row.Name).Take(250).ToArrayAsync(ct);
        return Result<string[]>.Success(keys);
    }

    public async Task<Result<bool>> WriteAsync(Guid actor, bool administrator, Guid environment, WorkspaceVariableRequest request,
        CancellationToken ct)
    {
        if (!await Allows(actor, administrator, environment, WorkspacePermission.WriteVariables, ct))
        {
            return Denied<bool>();
        }

        await writeValidator.ValidateAndThrowAsync(request, ct);

        var row = await database.WorkspaceVariables.SingleOrDefaultAsync(value =>
            value.EnvironmentId == environment && value.Name == request.Name, ct);
        if (row is null)
        {
            row = new WorkspaceVariable { EnvironmentId = environment, Name = request.Name };
            database.WorkspaceVariables.Add(row);
        }

        row.ProtectedValue = cipher.Encrypt(request.Value, Purpose(environment, request.Name));
        try
        {
            await database.SaveChangesAsync(ct);
            return Result<bool>.Success(true);
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Result<bool>.Failure(HttpStatusCode.Conflict, "WORKSPACE_CONFLICT");
        }
    }

    public async Task<Result<string>> RevealAsync(Guid actor, bool administrator, Guid environment, string name,
        WorkspacePermission action, Guid correlation, CancellationToken ct)
    {
        if (action is not (WorkspacePermission.CopyVariableValue or WorkspacePermission.ViewVariableValue) ||
            !await Allows(actor, administrator, environment, action, ct))
        {
            return Denied<string>();
        }

        await revealValidator.ValidateAndThrowAsync(new(name), ct);
        var encrypted = await database.WorkspaceVariables.AsNoTracking().Where(row => row.EnvironmentId == environment && row.Name == name)
            .Select(row => row.ProtectedValue).SingleOrDefaultAsync(ct);
        if (encrypted is null)
        {
            return Result<string>.Failure(HttpStatusCode.NotFound, "WORKSPACE_VARIABLE_NOT_FOUND");
        }

        database.Operations.Add(new AdminOperation
        {
            ActorId = actor,
            KeyHash = Guid.NewGuid().ToString("N"),
            RequestHash = cipher.LookupHash(Purpose(environment, name), "variable-audit"),
            Action = action.ToString(),
            CorrelationId = correlation,
            OccurredAt = clock.GetUtcNow(),
            ResponseJson = "{}"
        });
        await database.SaveChangesAsync(ct);
        return Result<string>.Success(cipher.Decrypt(encrypted, Purpose(environment, name)));
    }

    private async Task<bool> Allows(Guid actor, bool admin, Guid environment, WorkspacePermission action, CancellationToken ct) =>
        (await access.PermissionsAsync(actor, admin, environment, ct) & action) == action;

    private static string Purpose(Guid environment, string name) => $"environment-variable:{environment:N}:{name}";

    private static Result<T> Denied<T>() => Result<T>.Failure(HttpStatusCode.NotFound, "WORKSPACE_RESOURCE_NOT_FOUND");
}
