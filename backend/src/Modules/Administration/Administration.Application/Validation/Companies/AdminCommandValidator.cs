using Administration.Application.DTOs.Commands;
using Administration.Application.Enums;
using FluentValidation;
using Company.Domain.Enums;

namespace Administration.Application.Validation.Companies;

public sealed class AdminCommandValidator : AbstractValidator<AdminCommand>
{
    public AdminCommandValidator()
    {
        RuleFor(value => value.Action).IsInEnum();
        RuleFor(value => value.Environment).IsInEnum().When(value => value.Environment.HasValue);
        RuleFor(value => value.Environment).NotNull().When(value => value.Action == AdminAction.IssueApiKey);
        RuleFor(value => value.TenantId).NotNull().NotEqual(Guid.Empty).When(value => value.Action != AdminAction.CreateTenant);
        RuleFor(value => value.Name).NotEmpty().MaximumLength(150).When(value => value.Action == AdminAction.CreateTenant);
        RuleFor(value => value.Address).MaximumLength(500);
        RuleFor(value => value.Rnc).MaximumLength(32);
        RuleFor(value => value.Website).MaximumLength(2048).Must(value => string.IsNullOrWhiteSpace(value) ||
            Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) && uri.UserInfo.Length == 0);
        RuleFor(value => value.SessionMinutes).InclusiveBetween(1, 1440);
        RuleFor(value => value.KeyDays).InclusiveBetween(1, 365);
        RuleFor(value => value.Scopes).Must(value => value != ApiScope.None && (value & ~ApiScope.AllVerifications) == 0);
        RuleFor(value => value.CredentialId).NotNull().NotEqual(Guid.Empty).When(value => value.Action is AdminAction.RotateKey or AdminAction.RevokeKey);
        RuleFor(value => value.Username).NotEmpty().MaximumLength(100).When(value => value.Action == AdminAction.CreateReader);
        RuleFor(value => value.Password).NotEmpty().MinimumLength(12).MaximumLength(128).When(value => value.Action is AdminAction.CreateReader or AdminAction.ResetReaderPassword);
        RuleFor(value => value.AccountId).NotNull().NotEqual(Guid.Empty).When(value => value.Action == AdminAction.ResetReaderPassword);
    }
}
