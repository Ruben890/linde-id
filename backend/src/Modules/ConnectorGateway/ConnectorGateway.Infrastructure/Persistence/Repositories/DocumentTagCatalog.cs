using Commons.Contracts.Connector.V1;
using LindeId.Connector.Contracts.Http.Documents;
using ConnectorGateway.Application.Interfaces;
using ConnectorGateway.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ConnectorGateway.Infrastructure.Persistence.Repositories;

public sealed class DocumentTagCatalog(GatewayDbContext database) : IDocumentTagCatalog
{
    public async Task<IReadOnlyList<DocumentTagDefinition>> FindActiveAsync(
        IReadOnlyCollection<string> ids, CancellationToken cancellationToken) =>
        await database.DocumentTags.AsNoTracking()
            .Where(row => row.IsEnabled && ids.Contains(row.Id))
            .OrderBy(row => row.Id)
            .Select(row => new DocumentTagDefinition(row.Id, row.IssuingCountryAlpha3, (DocumentType)row.DocumentKind, (DocumentTagSide)row.Side))
            .ToArrayAsync(cancellationToken);
}
