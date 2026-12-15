using System.Text.Json.Serialization;
using Verification.Domain.Enums.Scanner;

namespace Verification.Presentation.DTOs.Scanner;

public sealed record ScannerDocumentSelectionRequest([property: JsonRequired] ScannerDocumentProfile DocumentProfile,
    string? DocumentNumber = null)
{
    public override string ToString() => "ScannerDocumentSelectionRequest [REDACTED]";
}
