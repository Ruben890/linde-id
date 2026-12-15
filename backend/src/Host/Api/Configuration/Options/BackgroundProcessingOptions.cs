using LindeId.Api.Configuration.Enums;

namespace LindeId.Api.Configuration.Options;

public sealed class BackgroundProcessingOptions
{
    public const string SectionName = "Processing";
    public ProcessingRole Role { get; set; } = ProcessingRole.Integrated;
}
