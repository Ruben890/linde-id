namespace LindeId.Connector.Documents.Policies.Enums;

/// <summary>Decisiones de aceptación de la política empresarial.</summary>
public enum DocumentAcceptanceDecision
{
    /// <summary>No se aplicó una política.</summary>
    NotEvaluated,

    /// <summary>Cumple la política empresarial configurada.</summary>
    Accepted,

    /// <summary>Incumple una regla de aceptación.</summary>
    NotAccepted,

    /// <summary>Faltan evidencias para resolver la política.</summary>
    ReviewRequired
}
