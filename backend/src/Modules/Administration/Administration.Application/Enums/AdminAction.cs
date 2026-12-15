namespace Administration.Application.Enums;

public enum AdminAction
{
    CreateTenant,
    RotateKey,
    RevokeKey,
    SuspendTenant,
    EnableTenant,
    SetSessionLifetime,
    CreateReader,
    ResetReaderPassword,
    IssueApiKey
}
