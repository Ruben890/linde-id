using Company.Domain.Enums;
using Commons.Application.Interfaces.Security;
using Company.Application.DTOs.Companies;
using Company.Application.Interfaces;
using Company.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Company.Infrastructure.Persistence.Repositories;

public sealed class CompanyDirectory(CompanyDbContext database, ISecretCipher cipher,
    TimeProvider clock) : ICompanyDirectory
{
    public async Task<CompanyPage> ListAsync(string? search, bool? enabled, int page, CancellationToken ct, DeploymentEnvironment? environmentFilter = null)
    {
        var query = database.Accounts.AsNoTracking().AsQueryable();
        if (environmentFilter.HasValue)
        {
            query = query.Where(row => row.Environment == environmentFilter.Value);
        }

        if (enabled.HasValue)
        {
            query = query.Where(row => row.IsEnabled == enabled.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var nameHash = cipher.LookupHash(search.Trim().ToUpperInvariant(), "company-name");
            var id = Guid.TryParse(search, out var parsed) ? parsed : Guid.Empty;
            query = query.Where(row => (row.Id == id || row.AppId == id) || database.Companies.Any(profile => profile.TenantId == row.AppId && profile.NameHash == nameHash));
        }

        var total = await query.CountAsync(ct);
        var now = clock.GetUtcNow();
        var rows = await query.OrderBy(row => row.Environment).ThenBy(row => row.AppId).Skip((page - 1) * 25).Take(25).Select(row => new { row.Id, row.AppId, row.Environment, row.IsEnabled, row.Lifetime, Name = database.Companies.Where(profile => profile.TenantId == row.AppId).Select(profile => profile.ProtectedName).FirstOrDefault(), Count = database.Credentials.Count(key => key.TenantId == row.Id && key.Environment == row.Environment && key.RevokedAt == null && key.ExpiresAt > now) }).ToListAsync(ct);
        return new CompanyPage(rows.Select(row => new CompanySummary(row.Id, Name(row.AppId, row.Name), row.IsEnabled, row.Lifetime.Minutes, row.Count, AppId: row.AppId, Environment: row.Environment)).ToArray(), total, page, 25);
    }

    public async Task<CompanySummary?> FindCompanyAsync(Guid id, CancellationToken ct)
    {
        var tenant = await database.Accounts.AsNoTracking().Where(row => row.Id == id).SingleOrDefaultAsync(ct);
        if (tenant is null)
        {
            return null;
        }

        var profile = await database.Companies.AsNoTracking().SingleOrDefaultAsync(row => row.TenantId == tenant.AppId, ct);
        var now = clock.GetUtcNow();
        var count = await database.Credentials.CountAsync(row => row.TenantId == id && row.Environment == tenant.Environment && row.RevokedAt == null && row.ExpiresAt > now, ct);
        return new CompanySummary(id, Name(tenant.AppId, profile?.ProtectedName), tenant.IsEnabled, tenant.Lifetime.Minutes, count,
            DecryptOptional(profile?.ProtectedAddress, tenant.AppId, "address"),
            DecryptOptional(profile?.ProtectedWebsite, tenant.AppId, "website"),
            DecryptOptional(profile?.ProtectedRnc, tenant.AppId, "rnc"), tenant.AppId, tenant.Environment);
    }


    private string? DecryptOptional(string? value, Guid tenant, string field) =>
        value is null ? null : cipher.Decrypt(value, $"company:{tenant}:{field}");

    private string Name(Guid id, string? encrypted) => encrypted is null ? id.ToString() : cipher.Decrypt(encrypted, "company:" + id);
}
