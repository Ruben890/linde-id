namespace ConnectorGateway.Infrastructure.Catalog.Models;
internal sealed record CountrySnapshot(DateTimeOffset RefreshedAt, Dictionary<string, string> Countries);
