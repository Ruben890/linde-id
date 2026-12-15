namespace Commons.Contracts.Http;

public static class ApiProtocol
{
    public const string Scheme = "ApiKey";
    public const string CorrelationHeader = "X-Correlation-Id";
    public const string IdempotencyHeader = "Idempotency-Key";
    public const string VersionHeader = "If-Match";
    public const string TenantClaim = "identity:tenant";
    public const string CredentialClaim = "identity:credential";
    public const string LifetimeClaim = "identity:session-minutes";
    public const string ScopeClaim = "identity:scope";
    public const string CreateScope = "verifications:create";
    public const string ReadScope = "verifications:read";
    public const string ResumeScope = "verifications:resume";
    public const string CancelScope = "verifications:cancel";
    public const string CorrelationItem = "identity:correlation";
}
