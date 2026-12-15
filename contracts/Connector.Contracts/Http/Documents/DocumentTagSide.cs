namespace LindeId.Connector.Contracts.Http.Documents;

/// <summary>Lado definido por el catálogo; no se deduce del nombre del tag ni acredita una captura.</summary>
public enum DocumentTagSide
{
    /// <summary>Sin metadatos de lado; no habilita la clasificación del Scanner Web.</summary>
    Unspecified,
    /// <summary>Frente de una tarjeta o página de datos de un pasaporte.</summary>
    Front,
    /// <summary>Reverso de una tarjeta.</summary>
    Back
}
