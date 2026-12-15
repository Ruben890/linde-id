using Verification.Application.Enums;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Verification.Application.Services.Cryptography;

public static class SessionFingerprint
{
    public static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    public static string Request(SessionOperation operation, Guid id, long? version, string referenceHash) =>
        Hash(string.Join('|', operation, id.ToString("N"), version?.ToString(CultureInfo.InvariantCulture), referenceHash));
}
