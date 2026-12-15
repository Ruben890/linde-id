using LindeId.Connector.Contracts.Http.Documents;

namespace LindeId.Connector.Documents.Policies.DTOs;

internal sealed record DocumentTagCatalogResponse(DocumentTagDefinition[]? Value);
