using ConnectorGateway.Application.Interfaces;
using ConnectorGateway.Domain.Enums;
using Documents.Application.Interfaces;
using Documents.Domain.Enums;

namespace LindeId.Api.Composition.Adapters;

internal sealed class GatewayDocumentAcceptancePolicy(IAppDocumentPolicyStore policies) : IDocumentAcceptancePolicy
{
    public Task<bool> AllowsAsync(Guid tenantId, string country, DocumentKind kind, string? tag,
        CancellationToken cancellationToken)
    {
        CatalogDocumentKind? catalogKind = kind switch
        {
            DocumentKind.NationalId => CatalogDocumentKind.NationalId,
            DocumentKind.Passport => CatalogDocumentKind.Passport,
            _ => null
        };
        return policies.AllowsAsync(tenantId, country, catalogKind, tag, cancellationToken);
    }
}
