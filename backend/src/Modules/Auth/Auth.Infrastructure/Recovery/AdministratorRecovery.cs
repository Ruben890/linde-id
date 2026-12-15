using Auth.Application.Interfaces.Services;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Auth.Application.Configuration;
using Auth.Application.DTOs.Authentication;
using Auth.Application.Interfaces.Security;
using Auth.Infrastructure.Persistence.Contexts;
using Auth.Infrastructure.Persistence.Entities;
using Commons.Application.DTOs.Results;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Auth.Infrastructure.Recovery;

public sealed class AdministratorRecovery(
    AuthDbContext database,
    IAdminPasswords passwords,
    RecoveryOptions options,
    IValidator<RecoveryRequest> validator,
    TimeProvider clock) : IAdministratorRecovery
{
    private const string RecoveryAction = "SUPERUSER_RECOVERY";
    private const string RecoveryFailed = "ADMIN_RECOVERY_FAILED";

    public async Task<Result<bool>> ResetAsync(RecoveryRequest request, string operationsKey, Guid correlationId, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        if (options.OperationsKeySha256.Length != 64 || operationsKey.Length != 64 ||
            !CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(operationsKey)), Convert.FromHexString(options.OperationsKeySha256)))
        {
            return Failure();
        }
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var administrator = await database.Administrators.SingleOrDefaultAsync(row => row.TenantId == null && !row.IsManagedUser, cancellationToken);
        if (administrator is null)
        {
            return Failure();
        }
        administrator.ChangePassword(await passwords.HashAsync(request.NewPassword, cancellationToken));
        database.Operations.Add(new AuthenticationAudit
        {
            ActorId = administrator.Id,
            KeyHash = Guid.NewGuid().ToString("N"),
            Action = RecoveryAction,
            RequestHash = string.Empty,
            CorrelationId = correlationId,
            OccurredAt = clock.GetUtcNow(),
            ResponseJson = "{}"
        });
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Failure();
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Failure();
        }
    }

    private static Result<bool> Failure() => Result<bool>.Failure(HttpStatusCode.Unauthorized, RecoveryFailed);
}
