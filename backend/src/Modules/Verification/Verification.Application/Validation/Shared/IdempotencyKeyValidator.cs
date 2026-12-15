using Verification.Application.Enums.Validation;
using FluentValidation;

namespace Verification.Application.Validation.Shared;

public sealed class IdempotencyKeyValidator : AbstractValidator<string>
{
    public IdempotencyKeyValidator()
    {
        RuleFor(value => value).Cascade(CascadeMode.Stop).NotEmpty().WithErrorCode(SessionValidationCode.KEY_REQUIRED.ToString())
            .MaximumLength(128).WithErrorCode(SessionValidationCode.KEY_TOO_LONG.ToString())
            .Must(value => value.All(character => character >= '!' && character <= '~')).WithErrorCode(SessionValidationCode.KEY_FORMAT.ToString());
    }
}
