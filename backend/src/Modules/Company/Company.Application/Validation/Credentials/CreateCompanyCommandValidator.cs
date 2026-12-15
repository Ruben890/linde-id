using FluentValidation;
using Company.Application.DTOs.Commands;
using Company.Application.Enums.Validation;
using Company.Domain.Enums;

namespace Company.Application.Validation.Credentials;

public sealed class CreateCompanyCommandValidator : AbstractValidator<CreateCompanyCommand>
{
    public CreateCompanyCommandValidator()
    {
        RuleFor(command => command.Lifetime).NotNull().WithErrorCode(CompanyValidationCode.POLICY_REQUIRED.ToString());
        RuleFor(command => command.CorrelationId).NotEmpty().WithErrorCode(CompanyValidationCode.CORRELATION_REQUIRED.ToString());
        RuleFor(command => command.KeyLifetime).GreaterThan(TimeSpan.Zero).WithErrorCode(CompanyValidationCode.KEY_LIFETIME_INVALID.ToString());
        RuleFor(command => command.Scopes).Must(scopes => scopes != ApiScope.None && (scopes & ~ApiScope.AllVerifications) == ApiScope.None)
            .WithErrorCode(CompanyValidationCode.SCOPES_INVALID.ToString());
    }
}
