using Verification.Application.Enums;

namespace Verification.Application.DTOs.Liveness;

/// <summary>Resultado normalizado. El consumidor se hace cargo de borrar los bytes de la imagen de referencia.</summary>
public sealed record FaceLivenessEvidence(FaceLivenessStatus Status, byte[]? ReferenceImage = null);
