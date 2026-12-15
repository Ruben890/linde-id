using Verification.Domain.Enums.Scanner;

namespace Verification.Application.Interfaces.Scanner;

public interface IScannerSecret
{
    string Create(Guid id, ScannerGrantKind kind);
}
