using Commons.Infrastructure.Ocr.Models;
using Documents.Application.DTOs.Documents;
using Microsoft.Extensions.Logging;

namespace Documents.Infrastructure.Ocr.Interfaces;

internal interface IOcrLayoutProfile
{
    DocumentTextReadResult? Recognize(string text, IReadOnlyList<OcrLayoutLine> lines,
        DocumentInput input, ILogger logger);
}
