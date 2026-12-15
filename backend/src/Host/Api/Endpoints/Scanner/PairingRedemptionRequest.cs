using System.Text.Json.Serialization;

namespace LindeId.Api.Endpoints.Scanner;

public sealed record PairingRedemptionRequest([property: JsonRequired] string Code)
{
    public override string ToString() => "PairingRedemptionRequest [REDACTED]";
}
