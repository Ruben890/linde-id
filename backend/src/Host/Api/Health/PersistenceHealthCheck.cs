using Verification.Infrastructure.Persistence.Contexts;
using Company.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace LindeId.Api.Health;

internal sealed class PersistenceHealthCheck(IServiceScopeFactory scopes) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var sessions = scope.ServiceProvider.GetRequiredService<VerificationDbContext>();
            var tenants = scope.ServiceProvider.GetRequiredService<CompanyDbContext>();
            await tenants.Accounts.AsNoTracking().Select(row => new { row.Id, row.IsEnabled, row.Lifetime }).Take(1).ToArrayAsync(cancellationToken);
            await sessions.Sessions.AsNoTracking().Select(row => new { row.Id, row.Version, row.Status, row.CreatedAt, row.ExpiresAt }).Take(1).ToArrayAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception)
        {
            return HealthCheckResult.Unhealthy("Persistence unavailable.");
        }
    }
}
