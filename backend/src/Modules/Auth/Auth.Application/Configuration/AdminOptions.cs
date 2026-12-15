namespace Auth.Application.Configuration;

public sealed class AdminOptions
{
    public string CompanyName { get; set; } = "Linde ID";
    public string CompanyAddress { get; set; } = string.Empty;
    public string CompanyWebsite { get; set; } = string.Empty;
    public int SessionMinutes { get; set; } = 30;
    public string BootstrapUsername { get; set; } = string.Empty;
    public string BootstrapPassword { get; set; } = string.Empty;
    public string PublicApiBaseUrl { get; set; } = string.Empty;
    public int LoginPermitLimit { get; set; } = 10;
    public int RecoveryPermitLimit { get; set; } = 5;
    public int RateLimitWindowSeconds { get; set; } = 60;
}
