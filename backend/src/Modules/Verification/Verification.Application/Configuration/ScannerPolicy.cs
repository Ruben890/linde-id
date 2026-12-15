namespace Verification.Application.Configuration;

public sealed class ScannerPolicy
{
    public int TokenMinutes { get; set; } = 5;
    public int PairingMinutes { get; set; } = 15;
}
