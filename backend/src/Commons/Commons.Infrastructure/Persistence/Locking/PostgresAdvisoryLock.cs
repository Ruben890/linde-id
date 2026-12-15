using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Commons.Infrastructure.Persistence.Locking;

public sealed class PostgresAdvisoryLock<TContext>(TContext database) where TContext : DbContext
{
    public Task AcquireAsync(Guid tenantId, string scope, CancellationToken cancellationToken)
    {
        var transaction = database.Database.CurrentTransaction ?? throw new InvalidOperationException("Transaction required for a transaction lock.");
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes($"{tenantId:N}:{scope}"));
        var key = BinaryPrimitives.ReadInt64BigEndian(digest);
        const string sql = "SET LOCAL lock_timeout = '3s'; SET LOCAL statement_timeout = '10s'; SELECT pg_advisory_xact_lock(@LockId)";
        return database.Database.GetDbConnection().ExecuteAsync(new CommandDefinition(sql, new
        {
            LockId = key
        },
            transaction.GetDbTransaction(), commandTimeout: 10, cancellationToken: cancellationToken));
    }
}
