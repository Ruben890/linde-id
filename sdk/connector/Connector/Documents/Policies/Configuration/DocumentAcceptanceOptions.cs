using Commons.Contracts.Connector.V1;
using LindeId.Connector.Documents.ValueObjects;

namespace LindeId.Connector.Documents.Policies.Configuration;

/// <summary>Política declarativa de aceptación; no acredita autenticidad ni reemplaza validaciones centrales.</summary>
public sealed class DocumentAcceptanceOptions
{
    /// <summary>Tipos admitidos; colección vacía no restringe el tipo en esta política de Observer.</summary>
    public HashSet<DocumentType> AllowedTypes { get; set; } = [];

    /// <summary>Diseños admitidos; requiere evidencia confiable del clasificador para aceptar una captura.</summary>
    public HashSet<DocumentTagId> AllowedTags { get; set; } = [];

    /// <summary>Máximo de días desde expiración; null no impone esta restricción adicional.</summary>
    public int? MaximumDaysExpired { get; set; }

    /// <summary>Fecha mínima de expiración permitida, inclusiva.</summary>
    public DateOnly? EarliestExpiration { get; set; }

    /// <summary>Fecha máxima de expiración permitida, inclusiva.</summary>
    public DateOnly? LatestExpiration { get; set; }
}
