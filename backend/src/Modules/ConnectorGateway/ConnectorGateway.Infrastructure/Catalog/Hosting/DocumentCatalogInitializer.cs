using ConnectorGateway.Domain.Entities;
using ConnectorGateway.Infrastructure.Catalog.Models;
using ConnectorGateway.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace ConnectorGateway.Infrastructure.Catalog.Hosting;

public sealed class DocumentCatalogInitializer(IServiceScopeFactory scopes, IEnumerable<DocumentTagSeed> defaults) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var definitions = defaults.OrderBy(tag => tag.Id, StringComparer.Ordinal).ToArray();
        var ids = definitions.Select(tag => tag.Id).ToArray();
        if (ids.Length == 0)
        {
            return;
        }

        if (ids.Distinct(StringComparer.Ordinal).Count() != ids.Length)
        {
            throw new InvalidOperationException("Duplicate document profile tags.");
        }

        foreach (var definition in definitions)
        {
            _ = Create(definition);
        }

        await using var scope = scopes.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<GatewayDbContext>();
        for (var attempt = 0; ; attempt++)
        {
            var existing = (await database.DocumentTags.AsNoTracking().Where(row => ids.Contains(row.Id))
                .Select(row => row.Id).ToArrayAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);
            database.DocumentTags.AddRange(definitions.Where(definition => !existing.Contains(definition.Id)).Select(Create));
            try
            {
                await database.SaveChangesAsync(cancellationToken);
                return;
            }
            catch (DbUpdateException error) when (attempt < 3 && error.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, TableName: "document_tags" })
            {
                database.ChangeTracker.Clear();
            }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static DocumentTag Create(DocumentTagSeed definition)
    {
        var tag = DocumentTag.Create(definition.Id, definition.Country, definition.Kind);
        tag.SetSide(definition.Side);
        tag.SetProfile(definition.Profile, definition.ProfileName, definition.Edition);
        return tag;
    }
}
