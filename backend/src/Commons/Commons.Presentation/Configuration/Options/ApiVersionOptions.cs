namespace Commons.Presentation.Configuration.Options;

public sealed class ApiVersionOptions
{
    public const string SectionName = "Api";

    public string Version { get; set; } = "v1";
}
