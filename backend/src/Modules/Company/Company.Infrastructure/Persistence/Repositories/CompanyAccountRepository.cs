using Commons.Infrastructure.Persistence.Transactions;
using Company.Infrastructure.Persistence.Transactions;
using Company.Application.Enums.Auditing;
using Company.Application.Interfaces.Repositories;
using Company.Domain.Entities;
using Company.Domain.ValueObjects;
using Company.Infrastructure.Persistence.Contexts;
using Company.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Company.Infrastructure.Persistence.Repositories;

public sealed class CompanyAccountRepository(CompanyDbContext database, TimeProvider clock, EfUnitOfWork<CompanyDbContext> unitOfWork) : ICompanyAccountRepository
{
    public async Task CreateAsync(CompanyAccount tenant, ApiCredential credential, Guid correlationId, CancellationToken cancellationToken)
    {
        await unitOfWork.BeginAsync(cancellationToken);
        database.Accounts.Add(tenant);
        database.Credentials.Add(credential);
        Audit(tenant.Id, credential.Id, correlationId, CompanyAuditAction.CREATED);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task RotateAsync(Guid tenantId, Guid oldCredentialId, ApiCredential replacement, Guid correlationId, CancellationToken cancellationToken)
    {
        await unitOfWork.BeginAsync(cancellationToken);
        await CompanyWriteLock.AcquireAsync(database, tenantId, cancellationToken);
        var old = await FindCredentialAsync(tenantId, oldCredentialId, cancellationToken);
        if (old.RevokedAt is not null)
        {
            throw new InvalidOperationException("Credential already revoked; reconcile before retrying rotation.");
        }

        old.Revoke(clock.GetUtcNow());
        database.Credentials.Add(replacement);
        Audit(tenantId, replacement.Id, correlationId, CompanyAuditAction.CREDENTIAL_ROTATED);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task RevokeAsync(Guid tenantId, Guid credentialId, Guid correlationId, CancellationToken cancellationToken)
    {
        await unitOfWork.BeginAsync(cancellationToken);
        await CompanyWriteLock.AcquireAsync(database, tenantId, cancellationToken);
        var credential = await FindCredentialAsync(tenantId, credentialId, cancellationToken);
        credential.Revoke(clock.GetUtcNow());
        Audit(tenantId, credentialId, correlationId, CompanyAuditAction.CREDENTIAL_REVOKED);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task SetEnabledAsync(Guid tenantId, bool enabled, Guid correlationId, CancellationToken cancellationToken)
    {
        await unitOfWork.BeginAsync(cancellationToken);
        await CompanyWriteLock.AcquireAsync(database, tenantId, cancellationToken);
        var tenant = await database.Accounts.Where(tenant => tenant.Id == tenantId)
            .SingleOrDefaultAsync(cancellationToken) ?? throw new InvalidOperationException("CompanyAccount not found.");
        tenant.SetEnabled(enabled);
        var action = CompanyAuditAction.SUSPENDED;
        if (enabled)
        {
            action = CompanyAuditAction.ENABLED;
        }

        Audit(tenantId, null, correlationId, action);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task SetLifetimeAsync(Guid tenantId, SessionLifetime lifetime, Guid correlationId, CancellationToken cancellationToken)
    {
        await unitOfWork.BeginAsync(cancellationToken);
        await CompanyWriteLock.AcquireAsync(database, tenantId, cancellationToken);
        var tenant = await database.Accounts.Where(tenant => tenant.Id == tenantId)
            .SingleOrDefaultAsync(cancellationToken) ?? throw new InvalidOperationException("CompanyAccount not found.");
        tenant.ChangeLifetime(lifetime);
        Audit(tenantId, null, correlationId, CompanyAuditAction.POLICY_UPDATED);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    private async Task<ApiCredential> FindCredentialAsync(Guid tenantId, Guid credentialId, CancellationToken cancellationToken) =>
        await database.Credentials.Where(credential => credential.TenantId == tenantId && credential.Id == credentialId)
            .SingleOrDefaultAsync(cancellationToken) ?? throw new InvalidOperationException("Credential not found.");

    private void Audit(Guid tenantId, Guid? credentialId, Guid correlationId, CompanyAuditAction action)
    {
        if (correlationId == Guid.Empty)
        {
            throw new ArgumentException("Correlation identifier required.");
        }

        database.Audit.Add(new CompanyAuditRow
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CredentialId = credentialId,
            CorrelationId = correlationId,
            Action = action,
            OccurredAt = clock.GetUtcNow()
        });
    }
}
