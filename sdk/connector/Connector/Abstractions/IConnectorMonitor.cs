using LindeId.Connector.Monitoring;

namespace LindeId.Connector.Abstractions;

/// <summary>Consulta del estado del conector y errores técnicos saneados.</summary>
public interface IConnectorMonitor
{
    /// <summary>Devuelve el estado operativo actual del conector.</summary>
    ConnectorStatus GetStatus();

    /// <summary>Devuelve una copia de errores recientes, sin tokens ni excepciones del proveedor.</summary>
    IReadOnlyList<ConnectorError> GetRecentErrors();

    /// <summary>Emite cambios de estado hasta cancelar; no emite documentos ni datos de personas.</summary>
    IAsyncEnumerable<ConnectorStatus> WatchAsync(CancellationToken cancellationToken = default);
}
