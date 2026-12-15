using FluentValidation;
using Verification.Application.Configuration.Options;
using Verification.Application.DTOs.Captures;
using Verification.Application.Validation.Sessions;
namespace Verification.Application.Validation.Captures;

public sealed class AuthorizeCaptureCommandValidator : AbstractValidator<AuthorizeCaptureCommand>
{
    public AuthorizeCaptureCommandValidator(CapturePolicy policy)
    {
        RuleFor(command => command.Caller).NotNull().SetValidator(new SessionCallerValidator());
        RuleFor(command => command.VerificationId).NotEmpty();
        RuleFor(command => command.Side).IsInEnum();
        RuleFor(command => command.Length).InclusiveBetween(1, policy.MaximumBytes);
        RuleFor(command => command.Sha256).NotEmpty().Matches(@"\A[0-9a-fA-F]{64}\z");
        RuleFor(command => command.ContentType).Must(value => value is "image/jpeg" or "image/png");
        RuleFor(command => command.IdempotencyKey).NotEmpty().MaximumLength(128).Matches(@"\A[!-~]+\z");
    }
}
