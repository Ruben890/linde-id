namespace Auth.Presentation.Security.Scanner;

public static class ScannerProtocol
{
    public const string Scheme = "Scanner";
    public const string Policy = "scanner-session";
    public const string SessionClaim = "scanner_session";
    public const string ExpiryClaim = "scanner_expiry";
}
