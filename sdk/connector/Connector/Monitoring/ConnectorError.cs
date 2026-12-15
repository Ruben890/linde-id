namespace LindeId.Connector.Monitoring;

/// <summary>Error técnico saneado con fecha UTC y código estable.</summary>
public sealed record ConnectorError(DateTimeOffset OccurredAt, string Code);
