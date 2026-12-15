using LindeId.Connector.Scanner.DTOs;

namespace LindeId.Connector.Scanner.Interfaces;

/// <summary>Extensión de la empresa; no sustituye autenticación ni validaciones de la plataforma.</summary>
public abstract class LindeIdScannerHooks
{
    /// <summary>Autoriza la sesión para el usuario de la empresa antes de usar su API key. Debe comprobar propiedad.</summary>
    /// <param name="context">Operación, usuario y sesión solicitada.</param>
    /// <param name="cancellationToken">Cancelación de la petición.</param>
    /// <returns>True únicamente si el usuario puede ejecutar esta operación.</returns>
    public abstract ValueTask<bool> AuthorizeAsync(ScannerHookContext context, CancellationToken cancellationToken);

    /// <summary>Permite lógica adicional antes de la llamada; no recibe ni modifica el cuerpo o token.</summary>
    public virtual ValueTask BeforeAsync(ScannerHookContext context, CancellationToken cancellationToken) => ValueTask.CompletedTask;

    /// <summary>Notifica un éxito upstream. Debe ser idempotente; no reemplaza ni cambia el resultado.</summary>
    public virtual ValueTask AfterAsync(ScannerHookContext context, CancellationToken cancellationToken) => ValueTask.CompletedTask;
}
