using Auth.Application.Interfaces.Repositories;
using System.Net;
using Commons.Application.Interfaces.Security;
using Auth.Application.DTOs.Authentication;
using Auth.Application.Interfaces.Security;
using Commons.Application.DTOs.Results;
using FluentValidation;

namespace Auth.Application.Services;

public sealed class AdministratorAuthentication(IAdministratorRepository users, IAdminPasswords passwords, IValidator<LoginRequest> loginValidator, IValidator<PasswordChangeRequest> passwordValidator, TimeProvider clock, ISecretCipher cipher)
{
    public async Task<Result<AdministratorIdentity>> LoginAsync(LoginRequest request, bool company, CancellationToken ct)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);
        var user = await users.FindAsync(cipher.LookupHash(request.Username.ToUpperInvariant(), "login"), ct);
        if (user is null || user.TenantId.HasValue != company || (user.LockedUntil > clock.GetUtcNow()) || (user.TenantId.HasValue && !await users.IsTenantEnabledAsync(user.TenantId.Value, ct)))
        {
            return Result<AdministratorIdentity>.Failure(HttpStatusCode.Unauthorized, "ADMIN_LOGIN_FAILED");
        }

        var valid = await passwords.VerifyAsync(user.PasswordHash, request.Password, ct);
        user.RecordLogin(valid, clock.GetUtcNow());
        if (!await users.SaveAsync(ct) || !valid)
        {
            return Result<AdministratorIdentity>.Failure(HttpStatusCode.Unauthorized, "ADMIN_LOGIN_FAILED");
        }

        return Result<AdministratorIdentity>.Success(new(user.Id, cipher.Decrypt(user.ProtectedUsername, "account:" + user.LoginHash), user.SecurityStamp, user.TenantId, user.IsManagedUser));
    }

    public async Task<Result<bool>> ChangePasswordAsync(Guid id, PasswordChangeRequest request, CancellationToken ct)
    {
        await passwordValidator.ValidateAndThrowAsync(request, ct);
        var user = await users.FindAsync(id, ct);
        if (user is null || !await passwords.VerifyAsync(user.PasswordHash, request.CurrentPassword, ct))
        {
            return Result<bool>.Failure(HttpStatusCode.Unauthorized, "ADMIN_LOGIN_FAILED");
        }

        user.ChangePassword(await passwords.HashAsync(request.NewPassword, ct));
        if (!await users.SaveAsync(ct))
        {
            return Result<bool>.Failure(HttpStatusCode.Conflict, "ADMIN_CONFLICT");
        }

        return Result<bool>.Success(true);
    }
}
