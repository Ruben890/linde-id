using SkiaSharp;

namespace Documents.Infrastructure.Ocr.Images;

internal sealed class OcrImage : IDisposable
{
    private readonly SKBitmap bitmap;

    public SKRect Bounds => SKRect.Create(bitmap.Width, bitmap.Height);

    public OcrImage(ReadOnlyMemory<byte> image)
    {
        using var data = SKData.CreateCopy(image.Span);
        using var codec = SKCodec.Create(data) ?? throw new InvalidDataException("Image cannot be decoded.");
        if (codec.Info.Width < 100 || codec.Info.Height < 100 ||
            (long)codec.Info.Width * codec.Info.Height > 12_000_000)
        {
            throw new InvalidDataException("Image dimensions exceed the processing limit.");
        }
        bitmap = SKBitmap.Decode(codec) ?? throw new InvalidDataException("Image cannot be decoded.");
    }

    public byte[] Crop(SKRect bounds, float scale = 1, float rotationDegrees = 0, bool enhanceContrast = false, bool grayscale = false)
    {
        bounds.Intersect(SKRect.Create(bitmap.Width, bitmap.Height));
        if (bounds.Width < 1 || bounds.Height < 1)
        {
            throw new InvalidDataException("OCR region is invalid.");
        }
        scale = Math.Min(scale, 2560f / Math.Max(bounds.Width, bounds.Height));
        var width = Math.Max(1, (int)(bounds.Width * scale));
        var height = Math.Max(1, (int)(bounds.Height * scale));
        var padding = grayscale ? 24 : 12;
        using var output = new SKBitmap(width + 2 * padding, height + 2 * padding, SKColorType.Bgra8888, SKAlphaType.Opaque);
        using var canvas = new SKCanvas(output);
        canvas.Clear(SKColors.White);
        var sampling = new SKSamplingOptions(SKCubicResampler.CatmullRom);
        using var contrastFilter = enhanceContrast
            ? SKColorFilter.CreateColorMatrix([
                1.5f, 0, 0, 0, -.25f,
                0, 1.5f, 0, 0, -.25f,
                0, 0, 1.5f, 0, -.25f,
                0, 0, 0, 1, 0])
            : null;
        using var grayscaleFilter = grayscale
            ? SKColorFilter.CreateColorMatrix([
                .299f, .587f, .114f, 0, 0,
                .299f, .587f, .114f, 0, 0,
                .299f, .587f, .114f, 0, 0,
                0, 0, 0, 1, 0])
            : null;
        using var paint = new SKPaint { ColorFilter = grayscaleFilter ?? contrastFilter };
        if (rotationDegrees == 0)
        {
            canvas.DrawBitmap(bitmap, bounds, new(padding, padding, width + padding, height + padding), sampling, paint);
        }
        else if (grayscale)
        {
            canvas.ClipRect(SKRect.Create(padding, padding, width, height));
            canvas.Translate(padding - bounds.Left * scale, padding - bounds.Top * scale);
            canvas.Scale(scale);
            canvas.RotateDegrees(rotationDegrees, bitmap.Width / 2f, bitmap.Height / 2f);
            canvas.DrawBitmap(bitmap, 0, 0, new SKSamplingOptions(SKFilterMode.Linear), paint);
        }
        else
        {
            canvas.Translate(width / 2f + padding, height / 2f + padding);
            canvas.RotateDegrees(rotationDegrees);
            canvas.Scale(scale);
            canvas.Translate(-bounds.MidX, -bounds.MidY);
            canvas.DrawBitmap(bitmap, 0, 0, sampling, paint);
        }
        canvas.Flush();
        try
        {
            using var encoded = output.Encode(SKEncodedImageFormat.Png, 100);
            return encoded.ToArray();
        }
        finally
        {
            output.Erase(SKColors.Transparent);
        }
    }

    public void Dispose()
    {
        bitmap.Erase(SKColors.Transparent);
        bitmap.Dispose();
    }
}
