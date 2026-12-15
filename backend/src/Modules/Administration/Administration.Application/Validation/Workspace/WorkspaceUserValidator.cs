using Administration.Application.DTOs.Workspace;
using FluentValidation;

namespace Administration.Application.Validation.Workspace;

public sealed class WorkspaceUserValidator : AbstractValidator<WorkspaceUserRequest>
{
    public WorkspaceUserValidator()
    {
        RuleFor(request => request.Username).Must(username => username?.Trim() is { Length: >= 1 and <= 100 });
        RuleFor(request => request.Password).NotEmpty().Length(12, 128);
    }
}
