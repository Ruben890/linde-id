using LindeId.Connector.Configuration;

namespace LindeId.Connector.Scanner.Configuration;

/// <summary>Configuración exclusiva del servidor de la empresa. Nunca enviarla al navegador.</summary>
public sealed class ScannerHttpOptions
{
    /// <summary>Carga los valores públicos del paquete; las credenciales permanecen vacías.</summary>
    public ScannerHttpOptions()
    {
        var defaults = ConnectorPackageDefaults.CreateOptions();
        ApiVersion = defaults.ApiVersion;
        AllowLoopbackHttp = defaults.AllowLoopbackHttp;
    }

    /// <summary>
    /// Destino obligatorio cuando la empresa registra el módulo opcional Scanner HTTP.
    /// El servidor de la empresa usa esta URL para crear sesiones y solicitar credenciales de captura.
    /// Configúralo con ScannerHttp:Gateway, ScannerHttp__Gateway o mediante AddLindeIdScannerHttp.
    /// Es una URL absoluta HTTPS. HTTP en loopback requiere activar AllowLoopbackHttp para pruebas locales.
    /// </summary>
    public Uri Gateway { get; set; } = new(string.Empty, UriKind.Relative);

    /// <summary>Versión de rutas de la plataforma.</summary>
    public string ApiVersion { get; set; }

    /// <summary>API key de la empresa, obtenida de secretos externos al paquete.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Prefijo de rutas en la API de la empresa. El Web Builder usa esta URL base.</summary>
    public string RoutePrefix { get; set; } = "/v1";

    /// <summary>Política ASP.NET Core de la empresa exigida para crear sesiones y emitir credenciales.</summary>
    public string AuthorizationPolicy { get; set; } = string.Empty;

    /// <summary>HTTP sin TLS exclusivamente hacia loopback de desarrollo.</summary>
    public bool AllowLoopbackHttp { get; set; }

    /// <summary>Límite de una llamada normal en segundos, entre 1 y 60.</summary>
    public int RequestTimeoutSeconds { get; set; } = 15;

    /// <summary>Límite de cada lectura SSE en segundos, entre 40 y 120.</summary>
    public int EventsTimeoutSeconds { get; set; } = 45;

    /// <summary>Máximo de solicitudes simultáneas, incluidas conexiones SSE; rango 1–256.</summary>
    public int MaximumConcurrency { get; set; } = 32;

    /// <summary>Vida máxima de conexiones agrupadas, en segundos; rango 1–3600.</summary>
    public int ConnectionLifetimeSeconds { get; set; } = 300;

    internal ScannerHttpOptions Snapshot() => (ScannerHttpOptions)MemberwiseClone();
}
