using Commons.Infrastructure.Ocr.Models;

namespace Commons.Infrastructure.Ocr.Interfaces;

public interface IOcrLayoutReader
{
    Task<IReadOnlyList<OcrLayoutLine>?> ReadLayoutAsync(byte[] image, CancellationToken cancellationToken);
}
