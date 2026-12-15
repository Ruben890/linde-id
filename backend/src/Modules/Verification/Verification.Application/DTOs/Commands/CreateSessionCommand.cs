using Verification.Application.DTOs.Requests;

namespace Verification.Application.DTOs.Commands;

public sealed record CreateSessionCommand(SessionCaller Caller, string ExternalReference, string IdempotencyKey);
