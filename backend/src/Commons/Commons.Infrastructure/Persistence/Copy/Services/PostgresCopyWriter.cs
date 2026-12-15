using EFCore.BulkExtensions;
using Microsoft.EntityFrameworkCore;

namespace Commons.Infrastructure.Persistence.Copy.Services;

public sealed class PostgresCopyWriter
{
    private const int BatchSize = 1000;

    public async Task<ulong> WriteAsync<TRow>(DbContext database, IAsyncEnumerable<TRow> rows,
        CancellationToken cancellationToken, TimeSpan? timeout = null) where TRow : class
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(rows);
        if (!database.Database.IsNpgsql() || database.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Bulk insert requires an active PostgreSQL transaction.");
        }

        var duration = timeout ?? TimeSpan.FromSeconds(30);
        if (duration <= TimeSpan.Zero || duration > TimeSpan.FromMinutes(10))
        {
            throw new ArgumentOutOfRangeException(nameof(timeout));
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(duration);
        var options = new BulkConfig { BulkCopyTimeout = (int)Math.Ceiling(duration.TotalSeconds) };
        var batch = new List<TRow>(BatchSize);
        ulong count = 0;
        await foreach (var row in rows.WithCancellation(deadline.Token).ConfigureAwait(false))
        {
            batch.Add(row);
            if (batch.Count == BatchSize)
            {
                await database.BulkInsertAsync(batch, options, cancellationToken: deadline.Token);
                count += (ulong)batch.Count;
                batch.Clear();
            }
        }

        if (batch.Count > 0)
        {
            await database.BulkInsertAsync(batch, options, cancellationToken: deadline.Token);
            count += (ulong)batch.Count;
        }

        deadline.Token.ThrowIfCancellationRequested();
        return count;
    }
}
