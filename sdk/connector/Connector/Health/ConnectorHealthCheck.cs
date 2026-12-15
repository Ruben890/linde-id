using LindeId.Connector.Abstractions;
using LindeId.Connector.Monitoring;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace LindeId.Connector.Health;

/// <summary>Health check del estado operativo del conector.</summary>
public sealed class ConnectorHealthCheck(IConnectorMonitor monitor) : IHealthCheck
{
    /// <summary>Devuelve salud según el monitor; no consulta documentos ni proveedores.</summary>
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var result = monitor.GetStatus() switch
        {
            ConnectorStatus.Ready => HealthCheckResult.Healthy(),
            ConnectorStatus.Fatal => HealthCheckResult.Unhealthy("CONNECTOR_CONFIGURATION_INVALID"),
            _ => HealthCheckResult.Degraded("CONNECTOR_NOT_READY")
        };
        return Task.FromResult(result);
    }
}
