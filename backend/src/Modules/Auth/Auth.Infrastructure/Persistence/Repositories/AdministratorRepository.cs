using Auth.Application.Interfaces.Repositories;
using Auth.Domain.Entities;
using Auth.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Auth.Infrastructure.Persistence.Repositories;

public sealed class AdministratorRepository(AuthDbContext database) : IAdministratorRepository
{
    public Task<Administrator?> FindAsync(string username, CancellationToken ct) => database.Administrators.SingleOrDefaultAsync(row => row.LoginHash == username, ct);
    public Task<Administrator?> FindAsync(Guid id, CancellationToken ct) => database.Administrators.SingleOrDefaultAsync(row => row.Id == id, ct);
    public Task<bool> IsTenantEnabledAsync(Guid id, CancellationToken ct) => database.Accounts.AnyAsync(row => row.Id == id && row.IsEnabled, ct);
    public Task<bool> ExistsAsync(CancellationToken ct) => database.Administrators.AnyAsync(row => row.TenantId == null && !row.IsManagedUser, ct);
    public async Task<bool> CreateInitialAsync(Administrator administrator, CancellationToken ct)
    {
        database.Administrators.Add(administrator);
        try
        {
            await database.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            database.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<bool> SaveAsync(CancellationToken ct)
    {
        try
        {
            await database.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
