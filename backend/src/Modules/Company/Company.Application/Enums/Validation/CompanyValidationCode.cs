namespace Company.Application.Enums.Validation;

public enum CompanyValidationCode
{
    TENANT_REQUIRED,
    CREDENTIAL_REQUIRED,
    CORRELATION_REQUIRED,
    SCOPES_INVALID,
    KEY_LIFETIME_INVALID,
    POLICY_REQUIRED,
}
