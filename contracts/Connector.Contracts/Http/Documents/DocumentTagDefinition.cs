using System.Text.Json.Serialization;
using Commons.Contracts.Connector.V1;

namespace LindeId.Connector.Contracts.Http.Documents;

/// <summary>Metadatos resueltos desde el catálogo: diseño, país, tipo y lado. No contienen evidencia de una captura.</summary>
/// <param name="Id">Clave estable configurada por el operador, hasta 64 caracteres.</param>
/// <param name="IssuingCountryAlpha3">País emisor en código alfa-3.</param>
/// <param name="DocumentType">Tipo de documento habilitado.</param>
[method: JsonConstructor]
public sealed record DocumentTagDefinition(
    string Id,
    string IssuingCountryAlpha3,
    [property: JsonConverter(typeof(JsonStringEnumConverter<DocumentType>))] DocumentType DocumentType)
{
    /// <summary>Lado explícito; Unspecified conserva compatibilidad pero no permite clasificar en Web.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<DocumentTagSide>))]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public DocumentTagSide Side { get; init; }

    /// <summary>Construye metadatos con lado, conservando el constructor y Deconstruct anteriores de tres campos.</summary>
    public DocumentTagDefinition(string id, string issuingCountryAlpha3, DocumentType documentType, DocumentTagSide side)
        : this(id, issuingCountryAlpha3, documentType)
    {
        Side = side;
    }
}
