using Verification.Application.Enums.Validation;
using FluentValidation;
using Verification.Application.DTOs.Queries;

namespace Verification.Application.Validation.Sessions;

public sealed class GetSessionQueryValidator : AbstractValidator<GetSessionQuery>
{
    public GetSessionQueryValidator()
    {
        RuleFor(query => query.TenantId).NotEmpty().WithErrorCode(SessionValidationCode.TENANT_REQUIRED.ToString());
        RuleFor(query => query.CorrelationId).NotEmpty().WithErrorCode(SessionValidationCode.CORRELATION_REQUIRED.ToString());
        RuleFor(query => query.VerificationId).NotEmpty().WithErrorCode(SessionValidationCode.VERIFICATION_REQUIRED.ToString());
    }
}
