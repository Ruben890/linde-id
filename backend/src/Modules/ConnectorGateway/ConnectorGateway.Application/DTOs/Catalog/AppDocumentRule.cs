using ConnectorGateway.Domain.Enums;

namespace ConnectorGateway.Application.DTOs.Catalog;

public sealed record AppDocumentRule(string Country, CatalogDocumentKind Kind, string[]? Tags);

public sealed record AppDocumentPolicySettings(AppDocumentRule[]? Rules);
