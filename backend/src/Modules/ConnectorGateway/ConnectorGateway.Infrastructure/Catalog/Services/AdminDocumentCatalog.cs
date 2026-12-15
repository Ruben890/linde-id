using ConnectorGateway.Application.DTOs.Catalog;
using ConnectorGateway.Application.Interfaces;
using ConnectorGateway.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ConnectorGateway.Infrastructure.Catalog.Services;

public sealed class AdminDocumentCatalog(GatewayDbContext database) : IAdminDocumentCatalog
{
    public async Task<IReadOnlyList<AdminDocumentTag>> ListAsync(CancellationToken cancellationToken) =>
        await database.DocumentTags.AsNoTracking().OrderBy(tag => tag.Profile).ThenBy(tag => tag.Edition)
            .ThenBy(tag => tag.Id).Select(tag => new AdminDocumentTag(tag.Id, tag.IssuingCountryAlpha3,
                tag.DocumentKind, tag.Side, tag.Profile, tag.ProfileName, tag.Edition, tag.IsEnabled))
            .ToArrayAsync(cancellationToken);

    public async Task<bool> SetEnabledAsync(string id, bool enabled, CancellationToken cancellationToken) =>
        await database.DocumentTags.Where(tag => tag.Id == id)
            .ExecuteUpdateAsync(update => update.SetProperty(tag => tag.IsEnabled, enabled), cancellationToken) == 1;
}
