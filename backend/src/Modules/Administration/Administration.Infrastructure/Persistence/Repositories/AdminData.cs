using Company.Application.Interfaces;
using Company.Application.DTOs.Profiles;
using Company.Infrastructure.Security;
using System.Net;
using Dapper;
using Microsoft.EntityFrameworkCore.Storage;
using System.Text.Json;
using Administration.Application.DTOs.Commands;
using Auth.Application.DTOs.Credentials;
using Company.Application.DTOs.Companies;
using Administration.Application.Enums;
using Administration.Application.Interfaces.Repositories;
using Auth.Application.Interfaces.Security;
using Auth.Domain.Entities;
using Administration.Infrastructure.Persistence.Contexts;
using Administration.Infrastructure.Persistence.Entities;
using Commons.Application.DTOs.Results;
using Commons.Application.Interfaces.Security;
using Commons.Infrastructure.Persistence.Transactions;
using Company.Application.Configuration;
using Company.Domain.Entities;
using Company.Domain.Enums;
using Company.Domain.ValueObjects;
using Company.Infrastructure.Security.Credentials;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Administration.Infrastructure.Persistence.Repositories;

public sealed class AdminData(AdministrationDbContext database, ISecretCipher cipher, IAdminPasswords passwords, CredentialEnvironment environment, TimeProvider clock, EfUnitOfWork<AdministrationDbContext> unit, ICompanyDirectory companies, CompanyProfileProtection profiles) : IAdminData
{
    public async Task<IReadOnlyList<Auth.Application.DTOs.Authentication.ReaderSummary>> ReadersAsync(Guid tenant, CancellationToken ct)
    {
        var rows = await database.Administrators.AsNoTracking().Where(row => row.TenantId == tenant).OrderBy(row => row.Id).Take(100).Select(row => new { row.Id, row.LoginHash, row.ProtectedUsername }).ToListAsync(ct);
        return rows.Select(row => new Auth.Application.DTOs.Authentication.ReaderSummary(row.Id, cipher.Decrypt(row.ProtectedUsername, "account:" + row.LoginHash))).ToArray();
    }

    public Task<CompanyPage> ListAsync(string? search, bool? enabled, int page, CancellationToken ct, DeploymentEnvironment? environmentFilter = null) => companies.ListAsync(search, enabled, page, ct, environmentFilter);

    public Task<CompanySummary?> FindCompanyAsync(Guid id, CancellationToken ct) => companies.FindCompanyAsync(id, ct);

    public async Task<IReadOnlyList<CredentialSummary>> CredentialsAsync(Guid id, CancellationToken ct) => await database.Credentials.AsNoTracking().Where(row => row.TenantId == id).OrderByDescending(row => row.ExpiresAt).Take(100).Select(row => new CredentialSummary(row.Id, row.Scopes, row.ExpiresAt, row.RevokedAt != null, row.Environment, row.RevokedAt == null && row.ExpiresAt > clock.GetUtcNow() && database.Secrets.Any(secret => secret.CredentialId == row.Id && secret.TenantId == id))).ToListAsync(ct);
    public async Task<Result<OperationReceipt>> ExecuteAsync(AdminCommand command, Guid actor, string operationKey, Guid correlation, CancellationToken ct)
    {
        var key = cipher.LookupHash(operationKey, "admin-operation");
        var fingerprint = cipher.LookupHash(JsonSerializer.Serialize(command), "admin-request");
        var existing = await database.Operations.AsNoTracking().SingleOrDefaultAsync(row => row.ActorId == actor && row.KeyHash == key, ct);
        if (existing is not null)
        {
            if (existing.RequestHash != fingerprint)
            {
                return Failure(HttpStatusCode.Conflict, "IDEMPOTENCY_CONFLICT");
            }

            return Result<OperationReceipt>.Success(JsonSerializer.Deserialize<OperationReceipt>(existing.ResponseJson)!);
        }

        await unit.BeginAsync(ct);
        try
        {
            if (command.TenantId.HasValue)
            {
                await LockTenantAsync(command.TenantId.Value, ct);
            }

            var result = await ApplyAsync(command, ct);
            if (!result.IsSuccess)
            {
                await unit.RollbackAsync(ct);
                return result;
            }

            database.Operations.Add(new AdminOperation { ActorId = actor, KeyHash = key, RequestHash = fingerprint, Action = command.Action.ToString(), CorrelationId = correlation, OccurredAt = clock.GetUtcNow(), ResponseJson = JsonSerializer.Serialize(result.Value) });
            await unit.CommitAsync(ct);
            return result;
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await unit.RollbackAsync(ct);
            return Failure(HttpStatusCode.Conflict, "ADMIN_CONFLICT");
        }
    }

    private async Task<Result<OperationReceipt>> ApplyAsync(AdminCommand command, CancellationToken ct)
    {
        CompanyAccount? tenant;
        if (command.Action == AdminAction.CreateTenant)
        {
            tenant = CompanyAccount.Create(new SessionLifetime(command.SessionMinutes), command.Environment ?? environment.Value);
            database.Accounts.Add(tenant);
            database.Companies.Add(profiles.Create(tenant.Id, new CompanyRegistration(command.Name!, command.Address, command.Website, command.Rnc)));
            return Issue(tenant.Id, command with { Environment = tenant.Environment });
        }

        tenant = await database.Accounts.SingleOrDefaultAsync(row => row.Id == command.TenantId, ct);
        if (tenant is null)
        {
            return Failure(HttpStatusCode.NotFound, "TENANT_NOT_FOUND");
        }

        switch (command.Action)
        {
            case AdminAction.IssueApiKey:
                var destination = await FindOrCreateEnvironmentAsync(tenant, command.Environment ?? tenant.Environment, ct);
                return Issue(destination.Id, command with { Environment = destination.Environment });
            case AdminAction.RotateKey:
            case AdminAction.RevokeKey:
                var key = await database.Credentials.SingleOrDefaultAsync(row => row.TenantId == tenant.Id && row.Id == command.CredentialId, ct);
                if (key is null)
                {
                    return Failure(HttpStatusCode.NotFound, "CREDENTIAL_NOT_FOUND");
                }

                if (command.Action == AdminAction.RotateKey && key.RevokedAt != null)
                {
                    return Failure(HttpStatusCode.Conflict, "CREDENTIAL_REVOKED");
                }

                key.Revoke(clock.GetUtcNow());
                if (command.Action == AdminAction.RotateKey)
                {
                    return Issue(tenant.Id, command with
                    {
                        Scopes = key.Scopes,
                        Environment = key.Environment
                    });
                }

                break;
            case AdminAction.SuspendTenant:
                tenant.SetEnabled(false);
                break;
            case AdminAction.EnableTenant:
                tenant.SetEnabled(true);
                break;
            case AdminAction.SetSessionLifetime:
                tenant.ChangeLifetime(new SessionLifetime(command.SessionMinutes));
                break;
            case AdminAction.CreateReader:
                var hash = cipher.LookupHash(command.Username!.ToUpperInvariant(), "login");
                var reader = Administrator.Create(hash, await passwords.HashAsync(command.Password!, ct), cipher.Encrypt(command.Username, "account:" + hash), tenant.Id);
                database.Administrators.Add(reader);
                return Result<OperationReceipt>.Success(new(tenant.Id, AccountId: reader.Id));
            case AdminAction.ResetReaderPassword:
                var account = await database.Administrators.SingleOrDefaultAsync(row => row.Id == command.AccountId && row.TenantId == tenant.Id, ct);
                if (account is null)
                {
                    return Failure(HttpStatusCode.NotFound, "ACCOUNT_NOT_FOUND");
                }

                account.ChangePassword(await passwords.HashAsync(command.Password!, ct));
                break;
            default:
                return Failure(HttpStatusCode.BadRequest, "INVALID_REQUEST");
        }

        return Result<OperationReceipt>.Success(new(tenant.Id));
    }

    private async Task<CompanyAccount> FindOrCreateEnvironmentAsync(CompanyAccount tenant,
        DeploymentEnvironment target, CancellationToken cancellationToken)
    {
        if (tenant.Environment == target)
        {
            return tenant;
        }

        var existing = await database.Accounts.SingleOrDefaultAsync(account =>
            account.AppId == tenant.AppId && account.Environment == target, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var created = CompanyAccount.CreateEnvironment(tenant.AppId, tenant.Lifetime, target);
        database.Accounts.Add(created);
        return created;
    }

    private Result<OperationReceipt> Issue(Guid tenant, AdminCommand command)
    {
        var targetEnvironment = command.Environment ?? environment.Value;
        var material = new KeyMaterialGenerator().Generate();
        var key = ApiCredential.Create(material.CredentialId, tenant, material.Hash, command.Scopes, clock.GetUtcNow(), clock.GetUtcNow().AddDays(command.KeyDays), targetEnvironment);
        database.Credentials.Add(key);
        database.Secrets.Add(new CredentialSecret { CredentialId = key.Id, TenantId = tenant, ProtectedValue = cipher.Encrypt(material.Plaintext, SecretPurpose(targetEnvironment, tenant, key.Id)) });
        return Result<OperationReceipt>.Success(new(tenant, key.Id));
    }

    public async Task<Result<string>> CopyAsync(Guid tenantId, Guid credentialId, Guid actor, Guid correlation, CancellationToken ct)
    {
        await unit.BeginAsync(ct);
        await LockTenantAsync(tenantId, ct);
        var now = clock.GetUtcNow();
        var encrypted = await database.Credentials.Where(row => row.Id == credentialId && row.TenantId == tenantId && row.RevokedAt == null && row.ExpiresAt > now).Join(database.Secrets, row => new { row.Id, row.TenantId }, secret => new { Id = secret.CredentialId, secret.TenantId }, (row, secret) => new { secret.ProtectedValue, row.Environment }).SingleOrDefaultAsync(ct);
        if (encrypted is null)
        {
            await unit.RollbackAsync(ct);
            return Result<string>.Failure(HttpStatusCode.NotFound, "CREDENTIAL_COPY_UNAVAILABLE");
        }

        database.Operations.Add(new AdminOperation { ActorId = actor, KeyHash = Guid.NewGuid().ToString("N"), Action = "CREDENTIAL_COPIED", RequestHash = cipher.LookupHash(tenantId + ":" + credentialId, "copy-audit"), CorrelationId = correlation, OccurredAt = now, ResponseJson = "{}" });
        await unit.CommitAsync(ct);
        return Result<string>.Success(cipher.Decrypt(encrypted.ProtectedValue, SecretPurpose(encrypted.Environment, tenantId, credentialId)));
    }

    private Task LockTenantAsync(Guid tenant, CancellationToken ct) => database.Database.GetDbConnection().ExecuteAsync(new CommandDefinition("SELECT \"Id\" FROM tenancy.tenants WHERE \"Id\" = @tenant FOR UPDATE", new { tenant }, database.Database.CurrentTransaction!.GetDbTransaction(), cancellationToken: ct));
    private static string SecretPurpose(DeploymentEnvironment targetEnvironment, Guid tenant, Guid key) => $"api-key:{targetEnvironment}:{tenant}:{key}";
    private static Result<OperationReceipt> Failure(HttpStatusCode status, string code) => Result<OperationReceipt>.Failure(status, code);
}
