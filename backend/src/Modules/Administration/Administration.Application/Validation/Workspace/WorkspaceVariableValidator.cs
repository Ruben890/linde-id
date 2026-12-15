using Administration.Application.DTOs.Workspace;
using FluentValidation;

namespace Administration.Application.Validation.Workspace;

public sealed class WorkspaceVariableValidator : AbstractValidator<WorkspaceVariableRequest>
{
    public WorkspaceVariableValidator()
    {
        RuleFor(request => request.Name).NotEmpty().Matches(@"\A[A-Za-z_][A-Za-z0-9_]{0,99}\z");
        RuleFor(request => request.Value).NotNull().MaximumLength(8192);
    }
}
