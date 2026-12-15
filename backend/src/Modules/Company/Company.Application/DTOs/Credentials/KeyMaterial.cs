namespace Company.Application.DTOs.Credentials;

public sealed record KeyMaterial(Guid CredentialId, string Plaintext, string Hash)
{
    public override string ToString() => "[REDACTED]";
}
