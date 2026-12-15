namespace LindeId.Connector.Documents.Policies.Enums;

/// <summary>Motivos tipados de aceptación o rechazo de la política empresarial.</summary>
public enum DocumentAcceptanceReason
{
    /// <summary>No existe política configurada.</summary>
    NotConfigured,

    /// <summary>Todas las reglas configuradas se cumplen.</summary>
    Allowed,

    /// <summary>No hay evidencia suficiente de clasificación.</summary>
    UnknownClassification,

    /// <summary>Tipo no admitido.</summary>
    TypeNotAllowed,

    /// <summary>Diseño no admitido.</summary>
    TagNotAllowed,

    /// <summary>Falta una fecha de expiración exigida.</summary>
    MissingExpiration,

    /// <summary>Fecha fuera del intervalo configurado.</summary>
    ExpirationOutOfRange,

    /// <summary>Supera los días de expiración admitidos.</summary>
    ExpiredBeyondAllowance
}
