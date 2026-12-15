using Commons.Application.Interfaces.Security;
using Company.Application.DTOs.Profiles;
using Company.Domain.ValueObjects;
using Company.Infrastructure.Persistence.Entities;

namespace Company.Infrastructure.Security;

public sealed class CompanyProfileProtection(ISecretCipher cipher)
{
    public CompanyProfile Create(Guid tenantId, CompanyRegistration input)
    {
        var name = new CompanyName(input.Name);
        return new CompanyProfile
        {
            TenantId = tenantId,
            ProtectedName = cipher.Encrypt(name.Value, "company:" + tenantId),
            NameHash = cipher.LookupHash(name.Value.ToUpperInvariant(), "company-name"),
            ProtectedAddress = EncryptOptional(input.Address, tenantId, "address"),
            ProtectedWebsite = EncryptOptional(input.Website, tenantId, "website"),
            ProtectedRnc = EncryptOptional(input.Rnc, tenantId, "rnc")
        };
    }

    private string? EncryptOptional(string? value, Guid tenantId, string field) =>
        string.IsNullOrWhiteSpace(value) ? null : cipher.Encrypt(value.Trim(), $"company:{tenantId}:{field}");
}
