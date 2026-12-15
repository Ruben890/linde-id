namespace Auth.Application.Interfaces.Security;

public interface IAdminPasswords
{
    Task<string> HashAsync(string password, CancellationToken cancellationToken);
    Task<bool> VerifyAsync(string hash, string password, CancellationToken cancellationToken);
}
