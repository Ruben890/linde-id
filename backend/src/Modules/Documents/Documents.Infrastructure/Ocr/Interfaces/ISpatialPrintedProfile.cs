using Documents.Application.Interfaces;
using Documents.Infrastructure.Ocr.Models;

namespace Documents.Infrastructure.Ocr.Interfaces;

internal interface ISpatialPrintedProfile : IDocumentTextProfile
{
    bool CanRead(string text);

    string ReadText(IReadOnlyList<OcrLine> lines);

    bool IsConsistent(string original, string candidate);
}
