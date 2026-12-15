using LindeId.Connector.Scanner.Enums;

namespace LindeId.Connector.Scanner.Services;

internal static class ScannerRoutes
{
    public const string ClientName = "Connector.Scanner";

    public static bool UsesApiKey(ScannerOperation operation) => operation is
        ScannerOperation.CreateSession or ScannerOperation.IssueToken or ScannerOperation.IssuePairing;

    public static bool IsGet(ScannerOperation operation) => operation is ScannerOperation.ReadSession or ScannerOperation.ReadEvents or ScannerOperation.ReadDocumentTags;

    public static string Path(ScannerOperation operation, Guid? id) => operation switch
    {
        ScannerOperation.CreateSession => "verifications",
        ScannerOperation.IssueToken => $"verifications/{id:D}/scanner-token",
        ScannerOperation.IssuePairing => $"verifications/{id:D}/pairing",
        ScannerOperation.RedeemPairing => "scanner/pairing/redeem",
        ScannerOperation.ReadSession => $"scanner/verifications/{id:D}",
        ScannerOperation.ReadDocumentTags => $"scanner/verifications/{id:D}",
        ScannerOperation.SelectDocument => $"scanner/verifications/{id:D}/document-profile",
        ScannerOperation.AuthorizeUpload => $"scanner/verifications/{id:D}/uploads/authorize",
        ScannerOperation.CancelSession => $"scanner/verifications/{id:D}/cancel",
        ScannerOperation.ReadEvents => $"scanner/verifications/{id:D}/events",
        _ => throw new ArgumentOutOfRangeException(nameof(operation))
    };
}
