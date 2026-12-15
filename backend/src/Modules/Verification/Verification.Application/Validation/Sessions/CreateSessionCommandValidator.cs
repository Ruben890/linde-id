using Verification.Application.Enums.Validation;
using FluentValidation;
using Verification.Application.DTOs.Commands;
using Verification.Application.Validation.Shared;

namespace Verification.Application.Validation.Sessions;

public sealed class CreateSessionCommandValidator : AbstractValidator<CreateSessionCommand>
{
    public CreateSessionCommandValidator()
    {
        RuleFor(command => command.Caller).NotNull().WithErrorCode(SessionValidationCode.CALLER_REQUIRED.ToString()).SetValidator(new SessionCallerValidator());
        RuleFor(command => command.ExternalReference).Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(SessionValidationCode.REFERENCE_REQUIRED.ToString())
            .MaximumLength(128).WithErrorCode(SessionValidationCode.REFERENCE_TOO_LONG.ToString())
            .Matches("^[A-Za-z0-9_-]+$").WithErrorCode(SessionValidationCode.REFERENCE_FORMAT.ToString());
        RuleFor(command => command.IdempotencyKey).NotNull().WithErrorCode(SessionValidationCode.KEY_REQUIRED.ToString()).SetValidator(new IdempotencyKeyValidator());
    }
}
