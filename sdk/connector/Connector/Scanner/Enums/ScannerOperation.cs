namespace LindeId.Connector.Scanner.Enums;

/// <summary>Operaciones HTTP permitidas; ninguna permite acceder a rutas administrativas.</summary>
public enum ScannerOperation
{
    /// <summary>Crea una sesión con la API key empresarial y referencia opaca.</summary>
    CreateSession,

    /// <summary>Emite o renueva la credencial temporal del Scanner.</summary>
    IssueToken,

    /// <summary>Emite un QR de un solo uso para la sesión autorizada.</summary>
    IssuePairing,

    /// <summary>Canjea el código de QR; no utiliza la API key.</summary>
    RedeemPairing,

    /// <summary>Lee el estado autorizado por el Bearer de sesión.</summary>
    ReadSession,

    /// <summary>Declara tipo y número antes de capturar.</summary>
    SelectDocument,

    /// <summary>Obtiene permiso de carga; no recibe la fotografía en este endpoint.</summary>
    AuthorizeUpload,

    /// <summary>Cancela respetando ETag e idempotencia.</summary>
    CancelSession,

    /// <summary>Transmite eventos SSE con reanudación por Last-Event-ID.</summary>
    ReadEvents,

    /// <summary>Lee los tags que la empresa acepta, resueltos contra el catálogo antes del arranque.</summary>
    ReadDocumentTags
}
