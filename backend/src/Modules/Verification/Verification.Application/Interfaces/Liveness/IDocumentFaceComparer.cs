using Verification.Domain.Entities.Captures;
using Verification.Domain.Enums.Scanner;

namespace Verification.Application.Interfaces.Liveness;

public interface IDocumentFaceComparer
{
    /// <summary>Compara la referencia del desafío con el retrato del snapshot documental validado.</summary>
    Task<bool> MatchesAsync(ScannerDocumentProfile profile, Capture verifiedFront, ReadOnlyMemory<byte> referenceImage,
        CancellationToken cancellationToken);
}
