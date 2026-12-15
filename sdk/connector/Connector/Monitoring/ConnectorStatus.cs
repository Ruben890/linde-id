namespace LindeId.Connector.Monitoring;

/// <summary>Estado operativo de conexión, independiente del resultado de documentos.</summary>
public enum ConnectorStatus
{
    /// <summary>El conector está preparando configuración y conexión.</summary>
    Starting,

    /// <summary>Conector disponible.</summary>
    Ready,

    /// <summary>Dependencia temporalmente no disponible; se reintenta con límites.</summary>
    Degraded,

    /// <summary>Configuración inválida que requiere intervención.</summary>
    Fatal,

    /// <summary>Conector detenido.</summary>
    Stopped
}
