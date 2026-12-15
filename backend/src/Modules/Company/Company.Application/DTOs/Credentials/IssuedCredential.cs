namespace Company.Application.DTOs.Credentials;

public sealed record IssuedCredential(Guid TenantId, Guid CredentialId, string ApiKey)
{
    public override string ToString() => "[REDACTED]";
}
