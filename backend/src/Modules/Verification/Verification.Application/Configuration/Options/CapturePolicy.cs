namespace Verification.Application.Configuration.Options;

public sealed class CapturePolicy
{
    public int UploadMinutes { get; set; } = 5;
    public long MaximumBytes { get; set; } = 10 * 1024 * 1024;
    public int MaximumRevisions { get; set; } = 3;
    public int MaximumAttempts { get; set; } = 3;
}
