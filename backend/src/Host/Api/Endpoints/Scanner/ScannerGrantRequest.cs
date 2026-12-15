using Verification.Domain.Enums.Scanner;

namespace LindeId.Api.Endpoints.Scanner;

public sealed record ScannerGrantRequest(ScannerDocumentProfile? DocumentProfile, int? ValidityMinutes = null);
