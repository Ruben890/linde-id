using Administration.Application.DTOs.Workspace;
using Administration.Application.Enums;
using FluentValidation;

namespace Administration.Application.Validation.Workspace;

public sealed class WorkspaceRoleValidator : AbstractValidator<WorkspaceRoleRequest>
{
    public WorkspaceRoleValidator()
    {
        RuleFor(request => request.Name).Must(name => name?.Trim() is { Length: >= 1 and <= 80 });
        RuleFor(request => request.Permissions).InclusiveBetween(1, (int)WorkspacePermission.AllVariables);
        RuleFor(request => request.DefaultEnvironment).IsInEnum();
    }
}
