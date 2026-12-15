using Microsoft.AspNetCore.Identity;

namespace Auth.Presentation.Security;

public static class AdminProtocol
{
    public const string CompanyScheme = "PlatformCompany";
    public static readonly string Scheme = IdentityConstants.ApplicationScheme;
    public const string AdministratorPolicy = "PlatformAdministrator";
    public const string ReaderPolicy = "CompanyReader";
    public const string Stamp = "admin_stamp";
    public const string Tenant = "admin_tenant";
    public const string AdministratorRole = "SystemAdministrator";
    public const string MemberRole = "CompanyMember";
    public const string ReaderRole = "TenantReader";
}
