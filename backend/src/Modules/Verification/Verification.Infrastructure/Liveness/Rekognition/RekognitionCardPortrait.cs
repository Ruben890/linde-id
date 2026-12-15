using Amazon.Rekognition.Model;
using SkiaSharp;

namespace Verification.Infrastructure.Liveness.Rekognition;

internal static class RekognitionCardPortrait
{
    private const float DominantAreaRatio = 2;
    private const float Margin = .15f;

    internal static SKRect? FindBounds(IReadOnlyList<FaceDetail> faces)
    {
        if (faces.Count < 2)
        {
            return null;
        }

        var regions = new SKRect[faces.Count];
        for (var index = 0; index < faces.Count; index++)
        {
            if (RekognitionFaceCrop.Bounds(faces[index].BoundingBox) is not { } bounds)
            {
                return null;
            }
            regions[index] = bounds;
        }

        Array.Sort(regions, static (left, right) => Area(right).CompareTo(Area(left)));
        var primary = regions[0];
        if (Area(primary) < DominantAreaRatio * Area(regions[1]))
        {
            return null;
        }

        primary.Inflate(primary.Width * Margin, primary.Height * Margin);
        var region = new SKRect(Math.Max(0, primary.Left), Math.Max(0, primary.Top),
            Math.Min(1, primary.Right), Math.Min(1, primary.Bottom));
        return regions.Skip(1).Any(region.IntersectsWith) ? null : region;
    }

    private static float Area(SKRect bounds) => bounds.Width * bounds.Height;
}
