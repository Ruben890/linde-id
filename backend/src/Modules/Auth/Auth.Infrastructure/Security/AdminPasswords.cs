using System.Security.Cryptography;
using System.Text;
using Auth.Application.Interfaces.Security;
using Konscious.Security.Cryptography;
using Microsoft.AspNetCore.Identity;

namespace Auth.Infrastructure.Security;

public sealed class AdminPasswords : IAdminPasswords, IDisposable
{
    private const string Prefix = "$argon2id$v=19$m=65536,t=3,p=4$";
    private readonly SemaphoreSlim capacity = new(2, 2);
    private readonly PasswordHasher<AdminPasswords> identityHasher = new();

    public Task<string> HashAsync(string password, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(identityHasher.HashPassword(this, password));
    }

    public async Task<bool> VerifyAsync(string hash, string password, CancellationToken ct)
    {
        if (!hash.StartsWith(Prefix, StringComparison.Ordinal))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                return identityHasher.VerifyHashedPassword(this, hash, password) != PasswordVerificationResult.Failed;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        var parts = hash[Prefix.Length..].Split('$');
        if (parts.Length != 2)
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[0]);
            var expected = Convert.FromBase64String(parts[1]);
            if (salt.Length != 16 || expected.Length != 32)
            {
                return false;
            }

            var actual = await DeriveAsync(password, salt, ct);
            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private async Task<byte[]> DeriveAsync(string password, byte[] salt, CancellationToken ct)
    {
        await capacity.WaitAsync(ct);
        var bytes = Encoding.UTF8.GetBytes(password);
        try
        {
            using var argon = new Argon2id(bytes)
            {
                Salt = salt,
                MemorySize = 65536,
                Iterations = 3,
                DegreeOfParallelism = 4
            };
            var hash = await argon.GetBytesAsync(32);
            ct.ThrowIfCancellationRequested();
            return hash;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
            capacity.Release();
        }
    }

    public void Dispose() => capacity.Dispose();
}
