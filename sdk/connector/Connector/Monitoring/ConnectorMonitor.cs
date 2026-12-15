using System.Runtime.CompilerServices;
using LindeId.Connector.Abstractions;

namespace LindeId.Connector.Monitoring;

/// <summary>Monitor acotado de estado y hasta 64 errores técnicos, sin PII.</summary>
public sealed class ConnectorMonitor : IConnectorMonitor
{
    private readonly object gate = new();
    private readonly Queue<ConnectorError> errors = new();
    private ConnectorStatus status = ConnectorStatus.Starting;

    /// <summary>Devuelve el estado operativo actual del conector.</summary>
    public ConnectorStatus GetStatus()
    {
        lock (gate)
        {
            return status;
        }
    }

    /// <summary>Devuelve una copia de errores recientes, sin tokens ni excepciones del proveedor.</summary>
    public IReadOnlyList<ConnectorError> GetRecentErrors()
    {
        lock (gate)
        {
            return errors.ToArray();
        }
    }

    internal void Set(ConnectorStatus value, string? code = null)
    {
        lock (gate)
        {
            status = value;
            if (code is not null)
            {
                errors.Enqueue(new(DateTimeOffset.UtcNow, code));
                while (errors.Count > 64)
                {
                    errors.Dequeue();
                }
            }
        }
    }

    /// <summary>Emite cambios de estado hasta cancelar; no emite documentos ni datos de personas.</summary>
    public async IAsyncEnumerable<ConnectorStatus> WatchAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ConnectorStatus? previous = null;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        do
        {
            var current = GetStatus();
            if (current != previous)
            {
                previous = current;
                yield return current;
            }
        }
        while (await timer.WaitForNextTickAsync(cancellationToken));
    }
}
