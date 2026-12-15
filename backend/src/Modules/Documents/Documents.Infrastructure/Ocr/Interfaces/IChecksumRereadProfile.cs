using Commons.Infrastructure.Ocr.Interfaces;
using Commons.Infrastructure.Ocr.Models;

namespace Documents.Infrastructure.Ocr.Interfaces;

internal interface IChecksumRereadProfile
{
    Task<string?> TryReadAsync(IReadOnlyList<OcrLayoutLine> lines, IOcrLayoutReader provider,
        byte[] image, CancellationToken cancellationToken);
}
