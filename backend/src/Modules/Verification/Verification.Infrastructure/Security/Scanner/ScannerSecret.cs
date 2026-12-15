using System.Security.Cryptography;
using System.Text;
using Verification.Application.Interfaces.Scanner;
using Verification.Domain.Enums.Scanner;

namespace Verification.Infrastructure.Security.Scanner;

public sealed class ScannerSecret(byte[] key) : IScannerSecret
{
    private readonly byte[] signingKey = key.ToArray();

    public string Create(Guid id, ScannerGrantKind kind) =>
        Convert.ToHexString(HMACSHA256.HashData(signingKey, Encoding.UTF8.GetBytes($"scanner-v1:{kind}:{id:N}")));
}
