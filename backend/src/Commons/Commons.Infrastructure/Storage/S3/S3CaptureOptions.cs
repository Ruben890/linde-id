namespace Commons.Infrastructure.Storage.S3;

public sealed class S3CaptureOptions
{
    public const string SectionName = "Captures:S3";
    public string Region { get; set; } = "us-east-1";
    public string Endpoint { get; set; } = string.Empty;
}
