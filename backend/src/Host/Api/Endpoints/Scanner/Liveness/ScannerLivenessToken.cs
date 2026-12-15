using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Verification.Application.DTOs.Liveness;

namespace LindeId.Api.Endpoints.Scanner.Liveness;

internal sealed class ScannerLivenessToken
{
    private readonly ITimeLimitedDataProtector protector = new EphemeralDataProtectionProvider()
        .CreateProtector("Identity.Scanner.Liveness.v1")
        .ToTimeLimitedDataProtector();

    public string Issue(BoundLivenessChallenge challenge) =>
        protector.Protect(JsonSerializer.Serialize(challenge), TimeSpan.FromMinutes(3));

    public BoundLivenessChallenge? Read(string? token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 2048)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<BoundLivenessChallenge>(protector.Unprotect(token));
        }
        catch (Exception error) when (error is CryptographicException or JsonException)
        {
            return null;
        }
    }
}
