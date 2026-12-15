using Commons.Infrastructure.Persistence.Transactions;
using Verification.Application.Interfaces.Events;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Sessions.Responses;
using Dapper;
using Microsoft.EntityFrameworkCore.Storage;
using Verification.Application.DTOs.Auditing;
using Verification.Application.DTOs.Operations;
using Verification.Application.Interfaces.Persistence;
using Verification.Infrastructure.Persistence.Contexts;
using Verification.Infrastructure.Persistence.Entities;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Verification.Infrastructure.Persistence.Transactions;

public sealed class SessionOperationStore(VerificationDbContext database, EfUnitOfWork<VerificationDbContext> unitOfWork, IProgressWriter? progress = null) : ISessionOperationStore
{
    public async Task BeginAsync(Guid tenantId, string operationLock, CancellationToken cancellationToken)
    {
        await unitOfWork.BeginAsync(cancellationToken);
        await LockAsync(tenantId, operationLock, cancellationToken);
    }

    public Task LockSessionAsync(Guid tenantId, Guid verificationId, CancellationToken cancellationToken) =>
        LockAsync(tenantId, $"session:{verificationId:N}", cancellationToken);

    public Task LockReferenceAsync(Guid tenantId, string referenceHash, CancellationToken cancellationToken) =>
        LockAsync(tenantId, $"reference:{referenceHash}", cancellationToken);

    public async Task<StoredOperation?> FindAsync(OperationContext context, CancellationToken cancellationToken)
    {
        var row = await database.Operations.AsNoTracking().Where(entry => entry.TenantId == context.TenantId &&
            entry.Operation == context.Operation && entry.KeyHash == context.KeyHash).SingleOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            return null;
        }

        return new StoredOperation(row.RequestHash, JsonSerializer.Deserialize<Result<SessionSnapshot>>(row.ResponseJson)!);
    }

    public void Record(OperationContext context, Result<SessionSnapshot> result)
    {
        database.Operations.Add(new IdempotencyRow
        {
            CorrelationId = context.CorrelationId,
            TenantId = context.TenantId,
            Operation = context.Operation,
            KeyHash = context.KeyHash,
            RequestHash = context.RequestHash,
            ResponseJson = JsonSerializer.Serialize(result)
        });
    }

    public void Audit(SessionAudit entry)
    {
        progress?.Audit(entry);
        database.Audit.Add(new SessionAuditRow
        {
            Id = Guid.NewGuid(),
            TenantId = entry.TenantId,
            VerificationId = entry.VerificationId,
            CorrelationId = entry.CorrelationId,
            Action = entry.Action,
            Version = entry.Version,
            OccurredAt = entry.OccurredAt
        });
    }

    public Task BeginAsync(CancellationToken cancellationToken) => unitOfWork.BeginAsync(cancellationToken);

    public Task CommitAsync(CancellationToken cancellationToken) => unitOfWork.CommitAsync(cancellationToken);

    public Task RollbackAsync(CancellationToken cancellationToken) => unitOfWork.RollbackAsync(cancellationToken);

    private Task<int> LockAsync(Guid tenantId, string scope, CancellationToken cancellationToken)
    {
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes($"{tenantId:N}:{scope}"));
        var key = BinaryPrimitives.ReadInt64BigEndian(digest);
        const string sql = "SET LOCAL lock_timeout = '3s'; SET LOCAL statement_timeout = '10s'; SELECT pg_advisory_xact_lock(@LockId)";
        var command = new CommandDefinition(sql, new { LockId = key },
            transaction: database.Database.CurrentTransaction!.GetDbTransaction(), commandTimeout: 10,
            cancellationToken: cancellationToken);
        return database.Database.GetDbConnection().ExecuteAsync(command);
    }
}
