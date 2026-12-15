using ConnectorGateway.Domain.Enums;

namespace ConnectorGateway.Application.DTOs.Catalog;

public sealed record AdminDocumentTag(string Id, string Country, CatalogDocumentKind Kind, CatalogDocumentSide Side,
    string? Profile, string? ProfileName, int? Edition, bool IsEnabled);
