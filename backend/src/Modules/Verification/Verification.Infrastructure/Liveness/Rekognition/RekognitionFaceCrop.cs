using Amazon.Rekognition.Model;
using SkiaSharp;

namespace Verification.Infrastructure.Liveness.Rekognition;

internal static class RekognitionFaceCrop
{
    private const int MaximumDecodePixels = 12_000_000;

    internal static byte[]? Encode(Stream image, SKRect region)
    {
        image.Position = 0;
        using var codec = SKCodec.Create(image);
        if (codec is null || codec.EncodedOrigin != SKEncodedOrigin.TopLeft ||
            (long)codec.Info.Width * codec.Info.Height > MaximumDecodePixels)
        {
            return null;
        }

        using var bitmap = SKBitmap.Decode(codec);
        if (bitmap is null)
        {
            return null;
        }

        var bounds = new SKRectI((int)MathF.Floor(region.Left * bitmap.Width),
            (int)MathF.Floor(region.Top * bitmap.Height), (int)MathF.Ceiling(region.Right * bitmap.Width),
            (int)MathF.Ceiling(region.Bottom * bitmap.Height));
        bounds.Intersect(SKRectI.Create(bitmap.Width, bitmap.Height));
        using var portrait = new SKBitmap();
        if (!bitmap.ExtractSubset(portrait, bounds))
        {
            return null;
        }

        using var encoded = portrait.Encode(SKEncodedImageFormat.Jpeg, 95);
        return encoded?.ToArray();
    }

    internal static SKRect? ReferenceBounds(BoundingBox box)
    {
        if (box is not { Left: { } x, Top: { } y, Width: { } width, Height: { } height } ||
            !float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(width) || !float.IsFinite(height) ||
            width is <= 0 or > 1 || height is <= 0 or > 1)
        {
            return null;
        }

        var bounds = new SKRect(Math.Max(0, x), Math.Max(0, y), Math.Min(1, x + width), Math.Min(1, y + height));
        return bounds.Width > 0 && bounds.Height > 0 ? bounds : null;
    }

    internal static SKRect? Bounds(BoundingBox? box)
    {
        if (box is not { Left: { } x, Top: { } y, Width: { } width, Height: { } height } ||
            !float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(width) || !float.IsFinite(height) ||
            x < 0 || y < 0 || width <= 0 || height <= 0 || x + width > 1 || y + height > 1)
        {
            return null;
        }

        return SKRect.Create(x, y, width, height);
    }
}
