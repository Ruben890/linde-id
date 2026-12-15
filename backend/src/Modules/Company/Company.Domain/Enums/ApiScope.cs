namespace Company.Domain.Enums;

[Flags]
public enum ApiScope
{
    None = 0,
    VerificationCreate = 1,
    VerificationRead = 2,
    VerificationResume = 4,
    VerificationCancel = 8,
    AllVerifications = VerificationCreate | VerificationRead | VerificationResume | VerificationCancel
}
