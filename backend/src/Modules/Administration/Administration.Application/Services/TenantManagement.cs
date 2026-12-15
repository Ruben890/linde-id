using Administration.Application.DTOs.Commands;
using Administration.Application.Interfaces.Repositories;
using Commons.Application.DTOs.Results;
using FluentValidation;

namespace Administration.Application.Services;
public sealed class TenantManagement(IAdminData data, IValidator<AdminCommand> validator)
{
    public async Task<Result<OperationReceipt>> ExecuteAsync(AdminCommand command, Guid actor, string key, Guid correlation, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(command, ct);
        if (!Guid.TryParse(key, out _))
        {
            return Result<OperationReceipt>.Failure(System.Net.HttpStatusCode.BadRequest, "IDEMPOTENCY_KEY_REQUIRED");
        }

        return await data.ExecuteAsync(command, actor, key, correlation, ct);
    }
}
