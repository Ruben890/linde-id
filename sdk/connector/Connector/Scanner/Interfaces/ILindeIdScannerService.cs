using LindeId.Connector.Scanner.Enums;
using Microsoft.AspNetCore.Http;

namespace LindeId.Connector.Scanner.Interfaces;

/// <summary>Puerto para endpoints propios; siempre aplica la política y la autorización del módulo.</summary>
public interface ILindeIdScannerService
{
    /// <summary>Ejecuta una operación conocida con el contrato HTTP original, sin registrar cuerpos.</summary>
    /// <param name="context">Petición, usuario autenticado y cancelación del consumidor.</param>
    /// <param name="operation">Operación del catálogo cerrado.</param>
    /// <param name="verificationId">UUID de la sesión cuando la operación lo requiere.</param>
    /// <returns>Resultado HTTP con estado upstream o ProblemDetails saneado.</returns>
    Task<IResult> ExecuteAsync(HttpContext context, ScannerOperation operation, Guid? verificationId = null);
}
