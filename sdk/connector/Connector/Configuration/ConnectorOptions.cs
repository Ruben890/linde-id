using Microsoft.Extensions.Configuration;

namespace LindeId.Connector.Configuration;

/// <summary>Opciones del conector saliente; Token e Id se suministran en el servidor de la empresa.</summary>
public sealed class ConnectorOptions
{
    /// <summary>
    /// Destino obligatorio de la conexión saliente del conector empresarial por gRPC o REST.
    /// Configúralo con Connector:Gateway, Connector__Gateway o mediante AddLindeIdConnector.
    /// Usa una URL absoluta HTTPS sin credenciales, parámetros de consulta ni fragmento.
    /// Para pruebas locales, HTTP en loopback requiere activar AllowLoopbackHttp.
    /// </summary>
    public Uri Gateway { get; set; } = new(string.Empty, UriKind.Relative);

    /// <summary>Prefijo de versión HTTP, por defecto v1; independiente de las versiones Protobuf.</summary>
    public string ApiVersion { get; set; } = "v1";

    /// <summary>UUID del conector registrado en la plataforma; clave de configuración Id.</summary>
    [ConfigurationKeyName("Id")]
    public Guid ConnectorId { get; set; }

    /// <summary>Credencial rotatoria del conector. Nunca incluirla en un paquete ni registrarla en logs.</summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>Transporte saliente: gRPC streaming por defecto o REST long polling.</summary>
    public TransportKind Transport { get; set; }

    /// <summary>Tiempo máximo de consulta al proveedor en segundos, entre 1 y 20.</summary>
    public int QueryTimeoutSeconds { get; set; } = 10;

    /// <summary>Permite HTTP sin TLS solo hacia loopback para pruebas locales.</summary>
    public bool AllowLoopbackHttp { get; set; }

    /// <summary>Límite de intercambio REST en segundos, entre 31 y 120.</summary>
    public int ExchangeTimeoutSeconds { get; set; } = 35;

    /// <summary>Límite de consulta del catálogo de países en segundos, entre 1 y 60.</summary>
    public int CountriesTimeoutSeconds { get; set; } = 10;

    /// <summary>Límite de consulta de tags en segundos, entre 1 y 60.</summary>
    public int DocumentTagsTimeoutSeconds { get; set; } = 10;

    /// <summary>Espera entre reintentos del catálogo en segundos, entre 1 y 60.</summary>
    public int DocumentTagsRetrySeconds { get; set; } = 2;

    /// <summary>Vida máxima de conexión agrupada en segundos, entre 1 y 3600.</summary>
    public int ConnectionLifetimeSeconds { get; set; } = 300;
}
