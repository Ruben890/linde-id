namespace LindeId.Connector.Documents.DTOs;

/// <summary>Campos documentales transitorios; valores ausentes no deben inventarse.</summary>
public sealed class ScannedIdentity
{
    /// <summary>Identificador documental leído; puede contener letras y números según el perfil.</summary>
    public string? DocumentNumber { get; init; }

    /// <summary>Nombres leídos del documento.</summary>
    public string? GivenNames { get; init; }

    /// <summary>Apellidos leídos del documento.</summary>
    public string? FamilyNames { get; init; }

    /// <summary>Fecha de nacimiento cuando la extracción pudo determinarla.</summary>
    public DateOnly? DateOfBirth { get; init; }

    /// <summary>Nacionalidad leída en código alfa-3.</summary>
    public string? NationalityAlpha3 { get; init; }

    /// <summary>Fecha de emisión leída, si está disponible.</summary>
    public DateOnly? IssuedAt { get; init; }

    /// <summary>Fecha de expiración leída, si está disponible.</summary>
    public DateOnly? ExpiresAt { get; init; }
}
