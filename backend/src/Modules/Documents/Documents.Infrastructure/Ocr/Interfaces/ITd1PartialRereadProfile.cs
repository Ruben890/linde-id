using Commons.Infrastructure.Ocr.Interfaces;
using Commons.Infrastructure.Ocr.Models;
using Documents.Infrastructure.Ocr.Images;

namespace Documents.Infrastructure.Ocr.Interfaces;

internal interface ITd1PartialRereadProfile
{
    bool AllowsWideRows(ReadOnlySpan<char> issuer);

    Task<string?> TryReadAsync(OcrImage source, string header, IReadOnlyList<OcrLayoutLine> lines,
        IOcrLayoutReader provider, CancellationToken token);
}
