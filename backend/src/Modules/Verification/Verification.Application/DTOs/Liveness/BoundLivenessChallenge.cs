namespace Verification.Application.DTOs.Liveness;

/// <summary>Vínculo de servidor entre un desafío del proveedor y la captura documental validada.</summary>
public sealed record BoundLivenessChallenge(Guid TenantId, Guid VerificationId, int AttemptNumber,
    Guid FrontCaptureId, string ProviderSessionId);
