using Verification.Application.Enums.Validation;
using FluentValidation;
using Verification.Application.DTOs.Commands;
using Verification.Application.Enums;
using Verification.Application.Validation.Shared;

namespace Verification.Application.Validation.Sessions;

public sealed class ChangeSessionCommandValidator : AbstractValidator<ChangeSessionCommand>
{
    public ChangeSessionCommandValidator()
    {
        RuleFor(command => command.Caller).NotNull().WithErrorCode(SessionValidationCode.CALLER_REQUIRED.ToString()).SetValidator(new SessionCallerValidator());
        RuleFor(command => command.VerificationId).NotEmpty().WithErrorCode(SessionValidationCode.VERIFICATION_REQUIRED.ToString());
        RuleFor(command => command.ExpectedVersion).GreaterThan(0).WithErrorCode(SessionValidationCode.VERSION_INVALID.ToString());
        RuleFor(command => command.Operation).Must(operation => operation is SessionOperation.Resume or SessionOperation.Cancel or SessionOperation.RetryDocument)
            .WithErrorCode(SessionValidationCode.OPERATION_INVALID.ToString());
        RuleFor(command => command.IdempotencyKey).NotNull().WithErrorCode(SessionValidationCode.KEY_REQUIRED.ToString()).SetValidator(new IdempotencyKeyValidator());
    }
}
