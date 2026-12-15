using Commons.Infrastructure.Ocr.Interfaces;
using Commons.Infrastructure.Ocr.Models;

namespace Documents.Infrastructure.Ocr.Interfaces;

internal interface ITd1LineRereadProfile
{
    Task<string?> TryReadAsync(IReadOnlyList<OcrLayoutLine> lines, IOcrLayoutReader provider, byte[] image,
        CancellationToken token);
}
