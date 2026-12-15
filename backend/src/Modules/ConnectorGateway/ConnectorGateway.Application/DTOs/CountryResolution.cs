namespace ConnectorGateway.Application.DTOs;
public sealed record CountryResolution(bool Available, IReadOnlyDictionary<string, string?> Countries);
