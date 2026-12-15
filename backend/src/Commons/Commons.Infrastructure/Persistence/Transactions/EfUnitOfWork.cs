using Commons.Application.Exceptions.Persistence;
using Commons.Application.Interfaces.Persistence;
using Microsoft.EntityFrameworkCore;
namespace Commons.Infrastructure.Persistence.Transactions;

public sealed class EfUnitOfWork<TContext>(TContext database) : IUnitOfWork where TContext : DbContext
{
    public async Task BeginAsync(CancellationToken cancellationToken)
    {
        if (database.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException("A unit of work is already active.");
        }
        await database.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        var transaction = database.Database.CurrentTransaction ?? throw new InvalidOperationException("No active unit of work.");
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            await transaction.DisposeAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException();
        }
    }

    public async Task RollbackAsync(CancellationToken cancellationToken)
    {
        var transaction = database.Database.CurrentTransaction;
        if (transaction is not null)
        {
            await transaction.RollbackAsync(cancellationToken);
            await transaction.DisposeAsync();
        }
        database.ChangeTracker.Clear();
    }
}
