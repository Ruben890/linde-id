using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Dapper;
using Company.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Company.Infrastructure.Persistence.Transactions;

internal static class CompanyWriteLock
{
    public static Task<int> AcquireAsync(CompanyDbContext database, Guid tenantId, CancellationToken cancellationToken)
    {
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes($"tenant:{tenantId:N}"));
        var lockId = BinaryPrimitives.ReadInt64BigEndian(digest);
        const string sql = "SET LOCAL lock_timeout = '3s'; SET LOCAL statement_timeout = '10s'; SELECT pg_advisory_xact_lock(@LockId)";
        var command = new CommandDefinition(sql, new { LockId = lockId },
            transaction: database.Database.CurrentTransaction!.GetDbTransaction(), commandTimeout: 10,
            cancellationToken: cancellationToken);
        return database.Database.GetDbConnection().ExecuteAsync(command);
    }
}
