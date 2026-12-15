using Commons.Application.DTOs.Results;
using Commons.Contracts.Sessions.Responses;
namespace Verification.Application.DTOs.Operations;

public sealed record StoredOperation(string RequestHash, Result<SessionSnapshot> Result);
