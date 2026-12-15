using SkiaSharp;
using Verification.Domain.Enums.Captures;

namespace Verification.Infrastructure.Storage.Quality;

internal static class DocumentImageQuality
{
    private const int MaximumPixels = 12_000_000;
    private const int MaximumAnalysisEdge = 640;
    private const double MinimumSharpness = 80;
    private const double MaximumGlare = 0.20;

    internal static QualityReason Evaluate(Stream stream, CancellationToken token, bool passportPhoto = false)
    {
        using var codec = SKCodec.Create(stream);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png))
        {
            return QualityReason.DOCUMENT_CROPPED;
        }

        var source = codec.Info;
        var ratio = (double)source.Width / source.Height;
        if (source.Width < 140 || source.Height < 140 ||
            (long)source.Width * source.Height > MaximumPixels ||
            (!passportPhoto && (source.Width < 240 || ratio is < 1.2 or > 2.1)))
        {
            return QualityReason.DOCUMENT_CROPPED;
        }

        // Request bounded decoder sampling where the codec supports it (e.g. JPEG).
        var scale = Math.Min(1f, (float)MaximumAnalysisEdge / Math.Max(source.Width, source.Height));
        var decodeSize = codec.GetScaledDimensions(scale);
        var decodeInfo = new SKImageInfo(decodeSize.Width, decodeSize.Height, SKColorType.Bgra8888, SKAlphaType.Opaque);
        using var decoded = new SKBitmap(decodeInfo);
        try
        {
            token.ThrowIfCancellationRequested();
            if (codec.GetPixels(decodeInfo, decoded.GetPixels()) != SKCodecResult.Success)
            {
                return QualityReason.DOCUMENT_CROPPED;
            }

            // Textract reads uploaded passport photos, including portrait-oriented photos.
            if (passportPhoto)
            {
                return QualityReason.NONE;
            }

            // Analyze interior print detail; a sharp card outline cannot pass a blank interior.
            var insetX = decoded.Width * 0.04f;
            var insetY = decoded.Height * 0.04f;
            var interior = new SKRect(insetX, insetY, decoded.Width - insetX, decoded.Height - insetY);
            var sampleWidth = Math.Min(512, (int)interior.Width);
            var sampleHeight = (int)Math.Round(sampleWidth * interior.Height / interior.Width);
            using var sample = new SKBitmap(sampleWidth, sampleHeight, SKColorType.Bgra8888, SKAlphaType.Opaque);
            try
            {
                using var canvas = new SKCanvas(sample);
                canvas.DrawBitmap(decoded, interior, new SKRect(0, 0, sample.Width, sample.Height),
                    new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None));
                canvas.Flush();
                return Measure(sample, token);
            }
            finally
            {
                sample.Erase(SKColors.Transparent);
            }
        }
        finally
        {
            decoded.Erase(SKColors.Transparent);
        }
    }

    private static QualityReason Measure(SKBitmap sample, CancellationToken token)
    {
        var width = sample.Width;
        var height = sample.Height;
        var pixels = sample.GetPixelSpan();
        var saturated = 0;
        double sum = 0;
        double squares = 0;
        for (var y = 1; y < height - 1; y++)
        {
            token.ThrowIfCancellationRequested();
            for (var x = 1; x < width - 1; x++)
            {
                var index = (y * width + x) * 4;
                var center = Luma(pixels, index);
                if (center >= 250)
                {
                    saturated++;
                }

                var laplacian = Luma(pixels, index - 4) + Luma(pixels, index + 4) +
                    Luma(pixels, index - width * 4) + Luma(pixels, index + width * 4) - 4 * center;
                sum += laplacian;
                squares += laplacian * laplacian;
            }
        }

        var count = (width - 2) * (height - 2);
        if ((double)saturated / count > MaximumGlare)
        {
            return QualityReason.IMAGE_GLARE;
        }

        var mean = sum / count;
        return squares / count - mean * mean < MinimumSharpness ? QualityReason.IMAGE_BLUR : QualityReason.NONE;
    }

    private static double Luma(ReadOnlySpan<byte> pixels, int index) =>
        0.114 * pixels[index] + 0.587 * pixels[index + 1] + 0.299 * pixels[index + 2];
}
