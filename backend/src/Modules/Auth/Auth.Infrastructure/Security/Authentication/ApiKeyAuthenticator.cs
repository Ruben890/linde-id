using Auth.Application.DTOs.Authentication;
using Company.Application.Configuration;
using Company.Domain.Enums;
using Auth.Application.Interfaces.Authentication;
using Company.Infrastructure.Persistence.Contexts;
using Company.Infrastructure.Security.Credentials;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;

namespace Auth.Infrastructure.Security.Authentication;

public sealed class ApiKeyAuthenticator(CompanyDbContext database, TimeProvider clock, CredentialEnvironment? environment = null) : IApiKeyAuthenticator
{
    public async Task<AuthenticatedTenant?> AuthenticateAsync(string apiKey, CancellationToken cancellationToken)
    {
        if (apiKey.Length != 76 || apiKey[32] != '.' || !Guid.TryParseExact(apiKey[..32], "N", out var id))
        {
            return null;
        }

        var now = clock.GetUtcNow();
        var targetEnvironment = environment?.Value ?? DeploymentEnvironment.Development;
        var credential = await database.Credentials.AsNoTracking().Where(row => row.Environment == targetEnvironment && row.Id == id && row.RevokedAt == null && row.ExpiresAt > now).Join(database.Accounts.AsNoTracking().Where(tenant => tenant.IsEnabled && tenant.Environment == targetEnvironment), row => row.TenantId, tenant => tenant.Id, (row, tenant) => new { row.Id, row.TenantId, row.KeyHash, row.Scopes, Lifetime = tenant.Lifetime }).SingleOrDefaultAsync(cancellationToken);
        if (credential is null || !CryptographicOperations.FixedTimeEquals(Convert.FromHexString(credential.KeyHash), Convert.FromHexString(KeyMaterialGenerator.Hash(apiKey))))
        {
            return null;
        }

        return new AuthenticatedTenant(credential.TenantId, credential.Id, credential.Scopes, credential.Lifetime.Minutes);
    }

    public async Task<AuthenticatedTenant?> ValidateAsync(Guid credentialId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var targetEnvironment = environment?.Value ?? DeploymentEnvironment.Development;
        var match = await database.Credentials.AsNoTracking().Where(row => row.Environment == targetEnvironment && row.Id == credentialId && row.RevokedAt == null && row.ExpiresAt > now).Join(database.Accounts.AsNoTracking().Where(tenant => tenant.IsEnabled && tenant.Environment == targetEnvironment), row => row.TenantId, tenant => tenant.Id, (row, tenant) => new { row.Id, row.TenantId, row.Scopes, Lifetime = tenant.Lifetime }).SingleOrDefaultAsync(cancellationToken);
        return match is null ? null : new AuthenticatedTenant(match.TenantId, match.Id, match.Scopes, match.Lifetime.Minutes);
    }
}
