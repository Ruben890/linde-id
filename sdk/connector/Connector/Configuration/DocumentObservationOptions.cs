namespace LindeId.Connector.Configuration;

/// <summary>Límites del procesamiento transitorio del Observer.</summary>
public sealed class DocumentObservationOptions
{
    /// <summary>Activa la observación documental cuando se registra un Observer.</summary>
    public bool Enabled { get; set; }

    /// <summary>Límite del callback en segundos, entre 1 y 5.</summary>
    public int TimeoutSeconds { get; set; } = 5;
}
