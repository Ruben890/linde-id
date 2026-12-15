using SkiaSharp;

namespace Documents.Infrastructure.Ocr.Models;

// OCR values are transient. Do not use records with a generated value-bearing ToString.
internal sealed class OcrLine(string text, SKRect bounds)
{
    public string Text { get; } = text;
    public SKRect Bounds { get; } = bounds;
}
