namespace ConnectorGateway.Application.Configuration;

public sealed class CountryCatalogOptions
{
    public const string SectionName = "Gateway:CountryCatalog";
    public string SourceRoot { get; set; } = string.Empty;
    public string CacheKey { get; set; } = "identity:iso:cldr48";
    public int HttpTimeoutSeconds { get; set; } = 15;
    public int ConnectionLifetimeSeconds { get; set; } = 300;
    public int RefreshCheckSeconds { get; set; } = 3600;
    public int LockSeconds { get; set; } = 120;
}
