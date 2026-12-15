using Company.Application.DTOs.Credentials;
using Company.Application.Interfaces.Credentials;
using System.Security.Cryptography;
using System.Buffers.Text;
using System.Text;

namespace Company.Infrastructure.Security.Credentials;

public sealed class KeyMaterialGenerator : IKeyMaterialGenerator
{
    public KeyMaterial Generate()
    {
        var id = Guid.NewGuid();
        var secret = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var plaintext = $"{id:N}.{secret}";
        return new KeyMaterial(id, plaintext, Hash(plaintext));
    }

    public static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
