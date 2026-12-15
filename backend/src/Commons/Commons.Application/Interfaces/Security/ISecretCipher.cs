namespace Commons.Application.Interfaces.Security;
public interface ISecretCipher
{
    string Encrypt(string plaintext, string purpose);
    string Decrypt(string ciphertext, string purpose);
    string LookupHash(string value, string purpose);
}
