using System.Text.Json;
using System.Text.Json.Serialization;
using LindeId.Connector.Errors;

namespace LindeId.Connector.Configuration;

/// <summary>Lee únicamente valores públicos incluidos por el editor del paquete NuGet.</summary>
public static class ConnectorPackageDefaults
{
    /// <summary>Crea opciones con los valores del paquete; después puede aplicar configuración del consumidor.</summary>
    /// <returns>Opciones nuevas con destino, identificador y token pendientes de configurar.</returns>
    public static ConnectorOptions CreateOptions()
    {
        var options = new ConnectorOptions();
        using var source = typeof(ConnectorPackageDefaults).Assembly.GetManifestResourceStream("Connector.PublicDefaults.json");
        if (source is null)
        {
            return options;
        }
        try
        {
            var defaults = JsonSerializer.Deserialize<PublicDefaults>(source) ?? throw new JsonException();
            options.ApiVersion = defaults.ApiVersion;
            options.QueryTimeoutSeconds = defaults.QueryTimeoutSeconds;
            options.AllowLoopbackHttp = defaults.AllowLoopbackHttp;
            if (!System.Text.RegularExpressions.Regex.IsMatch(options.ApiVersion, "^v[1-9][0-9]{0,8}$") ||
                options.QueryTimeoutSeconds is < 1 or > 20)
            {
                throw new JsonException();
            }
            return options;
        }
        catch (Exception exception) when (exception is JsonException)
        {
            throw new ConnectorConfigurationException("Invalid public package defaults; rebuild the SDK configuration.");
        }
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    private sealed class PublicDefaults
    {
        public string ApiVersion { get; init; } = "v1";
        public int QueryTimeoutSeconds { get; init; } = 10;
        public bool AllowLoopbackHttp { get; init; }
    }
}
