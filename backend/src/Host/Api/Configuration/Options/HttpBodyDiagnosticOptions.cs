namespace LindeId.Api.Configuration.Options;

public sealed class HttpBodyDiagnosticOptions
{
    public const string SectionName = "Telemetry:HttpBodies";
    public bool Enabled { get; set; }
    public int MaximumBodyBytes { get; set; } = 4096;
}
