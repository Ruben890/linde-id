using System.Security.Cryptography;
using System.Text;
using Commons.Application.Interfaces.Security;
using Commons.Infrastructure.Security.Configuration;

namespace Commons.Infrastructure.Security.Encryption;
public sealed class AesSecretCipher : ISecretCipher, IDisposable
{
    private readonly string active;
    private readonly Dictionary<string, byte[]> keys;
    private readonly byte[] lookup;
    public AesSecretCipher(EncryptionOptions options)
    {
        active = options.ActiveKeyId;
        if (options.Keys.Count is < 1 or > 5 || !options.Keys.ContainsKey(active) || options.Keys.Keys.Any(key => key.Length is < 1 or > 32 || !key.All(char.IsAsciiLetterOrDigit)))
        {
            throw new InvalidOperationException("Configure an external AES key ring and active key id.");
        }

        keys = options.Keys.ToDictionary(pair => pair.Key, pair => ReadKey(pair.Value), StringComparer.Ordinal);
        lookup = ReadKey(options.LookupKey);
    }

    public string Encrypt(string plaintext, string purpose)
    {
        var input = Encoding.UTF8.GetBytes(plaintext);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var encrypted = new byte[input.Length];
        var tag = new byte[16];
        try
        {
            using var aes = new AesGcm(keys[active], 16);
            aes.Encrypt(nonce, input, encrypted, tag, Encoding.UTF8.GetBytes(purpose));
            return $"{active}.{Convert.ToBase64String(nonce)}.{Convert.ToBase64String(tag)}.{Convert.ToBase64String(encrypted)}";
        }
        finally
        {
            CryptographicOperations.ZeroMemory(input);
        }
    }

    public string Decrypt(string ciphertext, string purpose)
    {
        var parts = ciphertext.Split('.');
        if (parts.Length != 4 || !keys.TryGetValue(parts[0], out var key))
        {
            throw new CryptographicException("Protected value unavailable.");
        }

        var encrypted = Convert.FromBase64String(parts[3]);
        var output = new byte[encrypted.Length];
        try
        {
            using var aes = new AesGcm(key, 16);
            aes.Decrypt(Convert.FromBase64String(parts[1]), encrypted, Convert.FromBase64String(parts[2]), output, Encoding.UTF8.GetBytes(purpose));
            return Encoding.UTF8.GetString(output);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(output);
        }
    }

    public string LookupHash(string value, string purpose) => Convert.ToHexStringLower(HMACSHA256.HashData(lookup, Encoding.UTF8.GetBytes(purpose + "\0" + value)));
    private static byte[] ReadKey(string encoded)
    {
        byte[] key;
        try
        {
            key = Convert.FromBase64String(encoded);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException("External encryption keys must be base64 encoded.");
        }

        if (key.Length != 32)
        {
            throw new InvalidOperationException("External encryption keys must contain 256 bits.");
        }

        return key;
    }

    public void Dispose()
    {
        foreach (var key in keys.Values)
        {
            CryptographicOperations.ZeroMemory(key);
        }

        CryptographicOperations.ZeroMemory(lookup);
    }
}
