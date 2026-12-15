using System.Security.Cryptography;
using System.Text;
using Commons.Application.Interfaces.Security;
using Commons.Contracts.Connector.V1;
using Commons.Infrastructure.Persistence.Transactions;
using ConnectorGateway.Application.Configuration;
using ConnectorGateway.Application.DTOs;
using ConnectorGateway.Application.Interfaces;
using ConnectorGateway.Domain.Entities;
using ConnectorGateway.Domain.Enums;
using ConnectorGateway.Infrastructure.Persistence.Contexts;
using Dapper;
using Google.Protobuf;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Company.Application.Configuration;

namespace ConnectorGateway.Infrastructure.Persistence.Repositories;

public sealed class ConnectorStore(GatewayDbContext database, ISecretCipher cipher, CredentialEnvironment environment, GatewayOptions options, TimeProvider clock, EfUnitOfWork<GatewayDbContext> unit) : IConnectorStore
{
    public async Task<ConnectorIdentity?> AuthenticateAsync(string credential, CancellationToken ct)
    {
        if (credential.Length != 97 || credential[32] != '.' || !Guid.TryParseExact(credential[..32], "N", out var id))
        {
            return null;
        }

        var now = clock.GetUtcNow();
        var match = await database.Credentials.AsNoTracking().Where(row => row.Id == id && row.Environment == (int)environment.Value && row.RevokedAt == null && row.ExpiresAt > now).Join(database.Accounts.Where(row => row.IsEnabled && row.Environment == environment.Value), row => row.TenantId, tenant => tenant.Id, (row, tenant) => row).SingleOrDefaultAsync(ct);
        if (match is null || !CryptographicOperations.FixedTimeEquals(Convert.FromHexString(match.Hash), SHA256.HashData(Encoding.UTF8.GetBytes(credential))))
        {
            return null;
        }

        return new(match.TenantId, match.ConnectorId, match.Id);
    }

    public async Task<bool> IsDocumentObserverAsync(ConnectorIdentity identity, CancellationToken ct)
    {
        var json = await database.Registrations.AsNoTracking()
            .Where(row => row.Id == identity.ConnectorId && row.TenantId == identity.TenantId)
            .Select(row => row.CapabilitiesJson).SingleOrDefaultAsync(ct);
        return json is not null && JsonParser.Default.Parse<ConnectorHello>(json).ObserveDocuments;
    }

    public async Task<bool> RegisterAsync(ConnectorIdentity identity, ConnectorHello hello, CancellationToken ct)
    {
        if (hello.ConnectorId != identity.ConnectorId.ToString() || (hello.ContractVersion is not ("1.1" or "1.2" or "1.3")) || (hello.ObserveDocuments && hello.ContractVersion is not ("1.2" or "1.3")) || (hello.Capabilities.Count == 0 && !hello.ObserveDocuments || hello.Capabilities.Count > 64) || hello.Capabilities.Any(capability => capability.IssuingCountryAlpha3.Length != 3 || !capability.IssuingCountryAlpha3.All(char.IsAsciiLetterUpper) || capability.DocumentType == DocumentType.Unspecified || !Enum.IsDefined(capability.DocumentType) || capability.Checks.Count is < 1 or > 5 || capability.Checks.Distinct().Count() != capability.Checks.Count || capability.Checks.Any(check => check == ValidationCapability.Unspecified || !Enum.IsDefined(check))) || hello.Capabilities.Select(capability => capability.IssuingCountryAlpha3 + ":" + capability.DocumentType).Distinct().Count() != hello.Capabilities.Count)
        {
            return false;
        }

        var row = await database.Registrations.SingleOrDefaultAsync(row => row.Id == identity.ConnectorId && row.TenantId == identity.TenantId, ct);
        if (row is null)
        {
            return false;
        }

        row.CapabilitiesJson = JsonFormatter.Default.Format(hello);
        row.LastSeenAt = clock.GetUtcNow();
        await database.SaveChangesAsync(ct);
        return true;
    }

    public async Task EnqueueAsync(Guid connectorId, ValidationJob job, CancellationToken ct)
    {
        if (!Guid.TryParse(job.JobId, out var id) || !Guid.TryParse(job.TenantId, out var tenant) || !Guid.TryParse(job.VerificationId, out var verification) || !Guid.TryParse(job.CorrelationId, out var correlation) || job.SchemaVersion != "1.1" || job.Identity is null || job.CalculateSize() > 32768 || job.RequestedChecks.Count is < 1 or > 5 || job.RequestedChecks.Distinct().Count() != job.RequestedChecks.Count)
        {
            throw new ArgumentException("Invalid validation job.");
        }

        var now = clock.GetUtcNow();
        var session = await database.Sessions.AsNoTracking().SingleOrDefaultAsync(row => row.Id == verification && row.TenantId == tenant && row.IsActive && row.ExpiresAt > now, ct);
        var registration = await database.Registrations.AsNoTracking().SingleOrDefaultAsync(row => row.Id == connectorId && row.TenantId == tenant, ct);
        var deadline = DateTimeOffset.FromUnixTimeMilliseconds(job.DeadlineUnixMs);
        if (session is null || registration is null || deadline <= now || deadline > session.ExpiresAt || session.CurrentAttempt != job.AttemptNumber)
        {
            throw new ArgumentException("Job session unavailable.");
        }

        var hello = JsonParser.Default.Parse<ConnectorHello>(registration.CapabilitiesJson);
        var capability = hello.Capabilities.SingleOrDefault(capability => capability.IssuingCountryAlpha3 == job.IssuingCountryAlpha3 && capability.DocumentType == job.DocumentType && job.RequestedChecks.All(capability.Checks.Contains));
        if (capability is null)
        {
            throw new ArgumentException("Capability unavailable.");
        }

        var existing = await database.Jobs.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id && row.TenantId == tenant, ct);
        var body = job.Clone();
        body.LeaseId = "";
        body.LeaseExpiresUnixMs = 0;
        var json = JsonFormatter.Default.Format(body);
        if (existing is not null)
        {
            if (cipher.Decrypt(existing.ProtectedRequest, Purpose(tenant, id, "request")) != json)
            {
                throw new ArgumentException("Job idempotency conflict.");
            }

            return;
        }

        database.Jobs.Add(ValidationJobRecord.Create(id, tenant, verification, connectorId, correlation, cipher.Encrypt(json, Purpose(tenant, id, "request")), deadline, capability.IdempotentQueries));
        await database.SaveChangesAsync(ct);
    }

    public async Task<ValidationJob?> LeaseAsync(ConnectorIdentity identity, CancellationToken ct)
    {
        await unit.BeginAsync(ct);
        var now = clock.GetUtcNow();
        var id = await database.Database.GetDbConnection().QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition("SELECT \"Id\" FROM gateway.jobs WHERE \"TenantId\"=@TenantId AND \"ConnectorId\"=@ConnectorId AND \"State\" IN (0,1,2) AND (\"LeaseUntil\" IS NULL OR \"LeaseUntil\" <= @now) ORDER BY \"Deadline\" LIMIT 1 FOR UPDATE SKIP LOCKED", new
        {
            identity.TenantId,
            identity.ConnectorId,
            now
        }, database.Database.CurrentTransaction!.GetDbTransaction(), cancellationToken: ct));
        if (!id.HasValue)
        {
            await unit.RollbackAsync(ct);
            return null;
        }

        var row = await database.Jobs.SingleAsync(row => row.Id == id && row.TenantId == identity.TenantId, ct);
        var active = await database.Sessions.AnyAsync(session => session.Id == row.VerificationId && session.TenantId == row.TenantId && session.IsActive && session.ExpiresAt > now, ct);
        if (!active)
        {
            row.Cancel();
            await unit.CommitAsync(ct);
            return null;
        }

        var assigned = row.Lease(now, TimeSpan.FromSeconds(options.LeaseSeconds));
        await unit.CommitAsync(ct);
        if (!assigned)
        {
            return null;
        }

        var job = JsonParser.Default.Parse<ValidationJob>(cipher.Decrypt(row.ProtectedRequest, Purpose(row.TenantId, row.Id, "request")));
        job.LeaseId = row.LeaseId!.Value.ToString();
        job.LeaseExpiresUnixMs = row.LeaseUntil!.Value.ToUnixTimeMilliseconds();
        return job;
    }

    public async Task<bool> AcknowledgeAsync(ConnectorIdentity identity, JobAcknowledgement acknowledgement, CancellationToken ct)
    {
        if (!Guid.TryParse(acknowledgement.JobId, out var id) || !Guid.TryParse(acknowledgement.LeaseId, out var lease))
        {
            return false;
        }

        await unit.BeginAsync(ct);
        var row = await LockedAsync(identity, id, ct);
        if (row is null || !row.Acknowledge(lease, clock.GetUtcNow()))
        {
            await unit.RollbackAsync(ct);
            return false;
        }

        await unit.CommitAsync(ct);
        return true;
    }

    public async Task<bool> CompleteAsync(ConnectorIdentity identity, ValidationResult result, CancellationToken ct)
    {
        if (!Guid.TryParse(result.JobId, out var id) || !Guid.TryParse(result.LeaseId, out var lease) || result.TenantId != identity.TenantId.ToString() || result.SchemaVersion != "1.1" || result.CalculateSize() > 65536 || result.Status == ValidationStatus.Unspecified || !Enum.IsDefined(result.Status))
        {
            return false;
        }

        await unit.BeginAsync(ct);
        var row = await LockedAsync(identity, id, ct);
        if (row is null || result.VerificationId != row.VerificationId.ToString() || result.CorrelationId != row.CorrelationId.ToString())
        {
            await unit.RollbackAsync(ct);
            return false;
        }

        var request = JsonParser.Default.Parse<ValidationJob>(cipher.Decrypt(row.ProtectedRequest, Purpose(row.TenantId, row.Id, "request")));
        var now = clock.GetUtcNow();
        if (result.AttemptNumber != request.AttemptNumber || result.Checks.Count != request.RequestedChecks.Count || result.Checks.Select(check => check.Capability).Distinct().Count() != result.Checks.Count || result.Checks.Any(check => !request.RequestedChecks.Contains(check.Capability) || check.Status == ValidationStatus.Unspecified || !Enum.IsDefined(check.Status)) || !await database.Sessions.AnyAsync(session => session.Id == row.VerificationId && session.TenantId == row.TenantId && session.IsActive && session.ExpiresAt > now && session.CurrentAttempt == result.AttemptNumber, ct))
        {
            await unit.RollbackAsync(ct);
            return false;
        }

        var json = JsonFormatter.Default.Format(result);
        if (!row.Complete(lease, now, cipher.Encrypt(json, Purpose(row.TenantId, row.Id, "result")), cipher.LookupHash(json, "connector-result")))
        {
            await unit.RollbackAsync(ct);
            return false;
        }

        await unit.CommitAsync(ct);
        return true;
    }

    public Task<bool> IsLeaseActiveAsync(ConnectorIdentity identity, Guid job, Guid lease, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        return database.Jobs.AsNoTracking().AnyAsync(row => row.Id == job && row.TenantId == identity.TenantId && row.ConnectorId == identity.ConnectorId && row.LeaseId == lease && row.State == JobState.Running && row.LeaseUntil > now && row.Deadline > now && database.Sessions.Any(session => session.Id == row.VerificationId && session.TenantId == row.TenantId && session.IsActive && session.ExpiresAt > now), ct);
    }

    public async Task CancelAsync(Guid tenantId, Guid jobId, CancellationToken ct)
    {
        var row = await database.Jobs.SingleOrDefaultAsync(row => row.Id == jobId && row.TenantId == tenantId, ct);
        if (row is null)
        {
            return;
        }

        row.Cancel();
        await database.SaveChangesAsync(ct);
    }

    private async Task<ValidationJobRecord?> LockedAsync(ConnectorIdentity identity, Guid id, CancellationToken ct)
    {
        await database.Database.GetDbConnection().ExecuteAsync(new CommandDefinition("SELECT \"Id\" FROM gateway.jobs WHERE \"Id\"=@id AND \"TenantId\"=@TenantId AND \"ConnectorId\"=@ConnectorId FOR UPDATE", new
        {
            id,
            identity.TenantId,
            identity.ConnectorId
        }, database.Database.CurrentTransaction!.GetDbTransaction(), cancellationToken: ct));
        return await database.Jobs.SingleOrDefaultAsync(row => row.Id == id && row.TenantId == identity.TenantId && row.ConnectorId == identity.ConnectorId, ct);
    }

    private string Purpose(Guid tenant, Guid id, string kind) => $"gateway:{environment.Value}:{tenant}:{id}:{kind}";
}
