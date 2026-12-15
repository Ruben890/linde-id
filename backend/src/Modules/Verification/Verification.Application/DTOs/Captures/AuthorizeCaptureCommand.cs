using Verification.Application.DTOs.Requests;
using Verification.Domain.Enums.Captures;
namespace Verification.Application.DTOs.Captures;

public sealed record AuthorizeCaptureCommand(SessionCaller Caller, Guid VerificationId, CaptureSide Side,
    long Length, string Sha256, string ContentType, string IdempotencyKey);
