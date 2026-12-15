namespace Verification.Application.Configuration.Options;

public sealed class LivenessResultOptions
{
    public const string SectionName = "LivenessResult";
    public string WorkerKeySha256 { get; set; } = string.Empty;
}
