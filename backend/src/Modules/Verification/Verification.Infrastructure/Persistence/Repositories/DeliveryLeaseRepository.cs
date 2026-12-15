using Commons.Infrastructure.Messaging.Persistence.Enums;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Verification.Infrastructure.Messaging.DTOs;
using Verification.Infrastructure.Messaging.Enums;
using Verification.Infrastructure.Persistence.Contexts;
namespace Verification.Infrastructure.Persistence.Repositories;

public sealed class DeliveryLeaseRepository(VerificationDbContext database)
{
    public async Task<DeliveryLease?> ClaimAsync(DeliveryQueue queue, CancellationToken cancellationToken)
    {
        var table = Table(queue);
        // Table names come only from a closed internal enum. Values always use parameters.
        var sql = $"""
            WITH candidate AS (
                SELECT "Id" FROM verification.{table}
                WHERE "Status" = @Pending AND "AvailableAt" <= now()
                  AND ("LeaseUntil" IS NULL OR "LeaseUntil" < now())
                ORDER BY "AvailableAt", "Id" FOR UPDATE SKIP LOCKED LIMIT 1
            )
            UPDATE verification.{table} AS job
            SET "LeaseId" = @LeaseId, "LeaseUntil" = now() + interval '60 seconds', "Attempts" = "Attempts" + 1
            FROM candidate WHERE job."Id" = candidate."Id"
            RETURNING job."Id", job."LeaseId", job."Attempts";
            """;
        return await database.Database.GetDbConnection().QuerySingleOrDefaultAsync<DeliveryLease>(
            new CommandDefinition(sql, new
            {
                Pending = (int)DeliveryStatus.Pending,
                LeaseId = Guid.NewGuid()
            }, commandTimeout: 10, cancellationToken: cancellationToken));
    }

    public Task FinishAsync(DeliveryQueue queue, DeliveryLease lease, bool success, bool permanent, CancellationToken cancellationToken)
    {
        var status = DeliveryStatus.Pending;
        if (success)
        {
            status = DeliveryStatus.Completed;
        }
        else if (permanent || lease.Attempts >= 8)
        {
            status = DeliveryStatus.Failed;
        }
        var delay = Math.Min(60, Math.Pow(2, Math.Min(lease.Attempts, 6))) + Random.Shared.NextDouble();
        var sql = $"""
            UPDATE verification.{Table(queue)} SET "Status" = @Status,
                "AvailableAt" = now() + @Delay * interval '1 second', "LeaseId" = NULL, "LeaseUntil" = NULL
            WHERE "Id" = @Id AND "LeaseId" = @LeaseId;
            """;
        return database.Database.GetDbConnection().ExecuteAsync(new CommandDefinition(sql,
            new
            {
                Status = (int)status,
                Delay = delay,
                lease.Id,
                lease.LeaseId
            }, commandTimeout: 10, cancellationToken: cancellationToken));
    }

    public Task DeferAsync(DeliveryQueue queue, DeliveryLease lease, CancellationToken cancellationToken)
    {
        // An open circuit made no provider attempt: preserve the delivery budget.
        var sql = $"""
            UPDATE verification.{Table(queue)} SET "Attempts" = "Attempts" - 1,
                "AvailableAt" = now() + interval '30 seconds', "LeaseId" = NULL, "LeaseUntil" = NULL
            WHERE "Id" = @Id AND "LeaseId" = @LeaseId;
            """;
        return database.Database.GetDbConnection().ExecuteAsync(new CommandDefinition(sql,
            new
            {
                lease.Id,
                lease.LeaseId
            }, commandTimeout: 10, cancellationToken: cancellationToken));
    }

    private static string Table(DeliveryQueue queue) => queue switch
    {
        DeliveryQueue.Notifications => "object_notifications",
        DeliveryQueue.Outbox => "outbox",
        _ => throw new ArgumentOutOfRangeException(nameof(queue))
    };
}
