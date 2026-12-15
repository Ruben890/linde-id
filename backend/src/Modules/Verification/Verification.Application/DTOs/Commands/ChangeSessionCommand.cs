using Verification.Application.DTOs.Requests;
using Verification.Application.Enums;

namespace Verification.Application.DTOs.Commands;

public sealed record ChangeSessionCommand(SessionCaller Caller, Guid VerificationId, long ExpectedVersion,
    SessionOperation Operation, string IdempotencyKey);
