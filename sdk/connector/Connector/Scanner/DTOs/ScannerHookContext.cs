using System.Security.Claims;
using LindeId.Connector.Scanner.Enums;

namespace LindeId.Connector.Scanner.DTOs;

/// <summary>Contexto sin cuerpos, credenciales ni números de documento para extensiones empresariales.</summary>
/// <param name="Operation">Operación solicitada.</param>
/// <param name="VerificationId">Sesión existente, o null antes de crear.</param>
/// <param name="User">Identidad autenticada por la API de la empresa.</param>
public sealed record ScannerHookContext(ScannerOperation Operation, Guid? VerificationId, ClaimsPrincipal User);
