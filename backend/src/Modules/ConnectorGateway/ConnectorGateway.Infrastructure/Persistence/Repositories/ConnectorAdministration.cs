using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Commons.Application.DTOs.Results;
using Commons.Application.Interfaces.Security;
using Commons.Infrastructure.Persistence.Transactions;
using ConnectorGateway.Application.DTOs;
using ConnectorGateway.Application.Interfaces;
using ConnectorGateway.Domain.Entities;
using ConnectorGateway.Infrastructure.Persistence.Contexts;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ConnectorGateway.Infrastructure.Persistence.Repositories;
public sealed class ConnectorAdministration(GatewayDbContext database, ISecretCipher cipher, TimeProvider clock, EfUnitOfWork<GatewayDbContext> unit) : IConnectorAdministration
{
    public async Task<IReadOnlyList<ConnectorKeySummary>> ListAsync(Guid tenant, CancellationToken ct) => await database.Credentials.AsNoTracking().Where(row => row.TenantId == tenant && database.Accounts.Any(account => account.Id == row.TenantId && (int)account.Environment == row.Environment)).OrderByDescending(row => row.ExpiresAt).Take(100).Join(database.Registrations, key => key.ConnectorId, registration => registration.Id, (key, registration) => new ConnectorKeySummary(key.Id, key.ConnectorId, key.ExpiresAt, key.RevokedAt != null, registration.LastSeenAt)).ToListAsync(ct);
    public async Task<Result<ConnectorKeySummary>> IssueAsync(ConnectorKeyCommand command, Guid actor, Guid correlation, Guid operation, CancellationToken ct)
    {
        if (command.TenantId == Guid.Empty || command.Days is < 1 or > 365 || operation == Guid.Empty)
        {
            return Result<ConnectorKeySummary>.Failure(HttpStatusCode.BadRequest, "INVALID_REQUEST");
        }

        await unit.BeginAsync(ct);
        await Lock(command.TenantId, ct);
        var hash = cipher.LookupHash(JsonSerializer.Serialize(command), "connector-admin");
        var replay = await database.Audits.SingleOrDefaultAsync(row => row.ActorId == actor && row.Id == operation, ct);
        if (replay is not null)
        {
            await unit.RollbackAsync(ct);
            if (replay.RequestHash != hash)
            {
                return Result<ConnectorKeySummary>.Failure(HttpStatusCode.Conflict, "IDEMPOTENCY_CONFLICT");
            }

            var prior = await database.Credentials.AsNoTracking().SingleAsync(row => row.Id == replay.CredentialId, ct);
            return Result<ConnectorKeySummary>.Success(new(prior.Id, prior.ConnectorId, prior.ExpiresAt, prior.RevokedAt != null, default));
        }

        var account = await database.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.Id == command.TenantId && row.IsEnabled, ct);
        if (account is null)
        {
            await unit.RollbackAsync(ct);
            return Result<ConnectorKeySummary>.Failure(HttpStatusCode.NotFound, "TENANT_UNAVAILABLE");
        }

        var connector = Guid.NewGuid();
        if (command.ReplaceCredentialId.HasValue)
        {
            var previous = await database.Credentials.SingleOrDefaultAsync(row => row.Id == command.ReplaceCredentialId && row.TenantId == command.TenantId && database.Accounts.Any(account => account.Id == row.TenantId && (int)account.Environment == row.Environment) && row.RevokedAt == null, ct);
            if (previous is null)
            {
                await unit.RollbackAsync(ct);
                return Result<ConnectorKeySummary>.Failure(HttpStatusCode.NotFound, "CREDENTIAL_UNAVAILABLE");
            }

            previous.RevokedAt = clock.GetUtcNow();
            connector = previous.ConnectorId;
        }
        else
        {
            database.Registrations.Add(new() { Id = connector, TenantId = command.TenantId, CapabilitiesJson = "{}", LastSeenAt = DateTimeOffset.UnixEpoch });
        }

        var id = Guid.NewGuid();
        var secret = id.ToString("N") + "." + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        var key = new ConnectorCredential
        {
            Id = id,
            ConnectorId = connector,
            TenantId = command.TenantId,
            Environment = (int)account.Environment,
            ExpiresAt = clock.GetUtcNow().AddDays(command.Days),
            Hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret))),
            ProtectedSecret = cipher.Encrypt(secret, Purpose(command.TenantId, id, (int)account.Environment))
        };
        database.Credentials.Add(key);
        database.Audits.Add(new() { Id = operation, ActorId = actor, TenantId = command.TenantId, CredentialId = id, CorrelationId = correlation, Action = "ISSUED", RequestHash = hash, OccurredAt = clock.GetUtcNow() });
        await unit.CommitAsync(ct);
        return Result<ConnectorKeySummary>.Success(new(id, connector, key.ExpiresAt, false, default));
    }

    public async Task<Result<bool>> RevokeAsync(Guid tenant, Guid credential, Guid actor, Guid correlation, CancellationToken ct)
    {
        await unit.BeginAsync(ct);
        await Lock(tenant, ct);
        var key = await database.Credentials.SingleOrDefaultAsync(row => row.Id == credential && row.TenantId == tenant && database.Accounts.Any(account => account.Id == row.TenantId && (int)account.Environment == row.Environment), ct);
        if (key is null)
        {
            await unit.RollbackAsync(ct);
            return Result<bool>.Failure(HttpStatusCode.NotFound, "CREDENTIAL_UNAVAILABLE");
        }

        key.RevokedAt ??= clock.GetUtcNow();
        Audit(tenant, credential, actor, correlation, "REVOKED");
        await unit.CommitAsync(ct);
        return Result<bool>.Success(true);
    }

    public async Task<Result<string>> CopyAsync(Guid tenant, Guid credential, Guid actor, Guid correlation, CancellationToken ct)
    {
        await unit.BeginAsync(ct);
        await Lock(tenant, ct);
        var now = clock.GetUtcNow();
        var key = await database.Credentials.SingleOrDefaultAsync(row => row.Id == credential && row.TenantId == tenant && database.Accounts.Any(account => account.Id == row.TenantId && (int)account.Environment == row.Environment) && row.RevokedAt == null && row.ExpiresAt > now, ct);
        if (key is null)
        {
            await unit.RollbackAsync(ct);
            return Result<string>.Failure(HttpStatusCode.NotFound, "CREDENTIAL_UNAVAILABLE");
        }

        var secret = cipher.Decrypt(key.ProtectedSecret, Purpose(tenant, credential, key.Environment));
        Audit(tenant, credential, actor, correlation, "COPIED");
        await unit.CommitAsync(ct);
        return Result<string>.Success(secret);
    }

    private void Audit(Guid tenant, Guid credential, Guid actor, Guid correlation, string action) => database.Audits.Add(new() { Id = Guid.NewGuid(), ActorId = actor, TenantId = tenant, CredentialId = credential, CorrelationId = correlation, Action = action, OccurredAt = clock.GetUtcNow() });
    private Task Lock(Guid tenant, CancellationToken ct) => database.Database.GetDbConnection().ExecuteAsync(new CommandDefinition("SELECT \"Id\" FROM tenancy.tenants WHERE \"Id\"=@tenant FOR UPDATE", new { tenant }, database.Database.CurrentTransaction!.GetDbTransaction(), cancellationToken: ct));
    private static string Purpose(Guid tenant, Guid credential, int environment) => $"connector:{(Company.Domain.Enums.DeploymentEnvironment)environment}:{tenant}:{credential}";
}
