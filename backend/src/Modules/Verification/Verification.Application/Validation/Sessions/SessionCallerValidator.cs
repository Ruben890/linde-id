using Verification.Application.Enums.Validation;
using FluentValidation;
using Verification.Application.DTOs.Requests;

namespace Verification.Application.Validation.Sessions;

public sealed class SessionCallerValidator : AbstractValidator<SessionCaller>
{
    public SessionCallerValidator()
    {
        RuleFor(caller => caller.TenantId).NotEmpty().WithErrorCode(SessionValidationCode.TENANT_REQUIRED.ToString());
        RuleFor(caller => caller.CorrelationId).NotEmpty().WithErrorCode(SessionValidationCode.CORRELATION_REQUIRED.ToString());
        RuleFor(caller => caller.LifetimeMinutes).GreaterThan(0).WithErrorCode(SessionValidationCode.LIFETIME_INVALID.ToString());
    }
}
