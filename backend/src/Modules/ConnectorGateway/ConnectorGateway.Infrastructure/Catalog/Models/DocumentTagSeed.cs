using ConnectorGateway.Domain.Enums;

namespace ConnectorGateway.Infrastructure.Catalog.Models;

public sealed record DocumentTagSeed(string Id, string Country, CatalogDocumentKind Kind, CatalogDocumentSide Side,
    string Profile, string ProfileName, int? Edition);
