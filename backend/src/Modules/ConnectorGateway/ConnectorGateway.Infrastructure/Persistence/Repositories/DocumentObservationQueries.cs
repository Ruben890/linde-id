using Commons.Contracts.Connector.V1;
using Company.Application.Configuration;
using ConnectorGateway.Application.Interfaces;
using ConnectorGateway.Infrastructure.Persistence.Contexts;
using ConnectorGateway.Infrastructure.Persistence.Entities;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Verification.Domain.Enums.Captures;

namespace ConnectorGateway.Infrastructure.Persistence.Repositories;

public sealed class DocumentObservationQueries(GatewayDbContext database, CredentialEnvironment environment,
    TimeProvider clock) : IDocumentObservationQueries
{
    // The existing column is PostgreSQL text. Preserve its server-side JSON cast and ordered lookup.
    public Task<Guid?> FindObserverTargetAsync(Guid tenantId, CancellationToken ct) =>
        database.Database.GetDbConnection().QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(
            "SELECT \"Id\" FROM gateway.registrations WHERE \"TenantId\"=@tenantId AND (\"CapabilitiesJson\"::jsonb ->> 'observeDocuments')::boolean = true ORDER BY \"LastSeenAt\" DESC, \"Id\" LIMIT 1",
            new
            {
                tenantId
            }, commandTimeout: 10, cancellationToken: ct));

    public async Task<bool> IsObservationCurrentAsync(DocumentScanned document, CancellationToken ct)
    {
        if (!Guid.TryParse(document.TenantId, out var tenant) || !Guid.TryParse(document.VerificationId, out var verification) ||
            !Guid.TryParse(document.CaptureId, out var capture) || !await IsSessionCurrentAsync(tenant, verification, document.AttemptNumber, ct))
        {
            return false;
        }
        return await database.Set<CaptureAccess>().AsNoTracking()
            .AnyAsync(row => row.TenantId == tenant && row.Id == capture && row.VerificationId == verification &&
                row.AttemptNumber == document.AttemptNumber &&
                (row.Status == CaptureStatus.UPLOADED ||
                 row.Status == CaptureStatus.PROCESSING ||
                 row.Status == CaptureStatus.ACCEPTED), ct);
    }

    private Task<bool> IsSessionCurrentAsync(Guid tenantId, Guid verificationId, uint attempt, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        return database.Sessions.AsNoTracking().AnyAsync(session => session.TenantId == tenantId &&
            session.Id == verificationId && session.CurrentAttempt == attempt && session.IsActive && session.ExpiresAt > now &&
            database.Accounts.Any(tenant => tenant.Id == tenantId && tenant.IsEnabled && tenant.Environment == environment.Value), ct);
    }
}
