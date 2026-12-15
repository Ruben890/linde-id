using Amazon.Runtime;
using Amazon.Textract;
using Amazon.Textract.Model;

using Commons.Infrastructure.Ocr.Interfaces;
using Commons.Infrastructure.Ocr.Models;

namespace Commons.Infrastructure.Ocr.Adapters;

internal sealed class AwsTextractLineReader(IAmazonTextract client) : IOcrLayoutReader
{
    public async Task<IReadOnlyList<OcrLayoutLine>?> ReadLayoutAsync(byte[] crop, CancellationToken cancellationToken)
    {
        using var bytes = new MemoryStream(crop, writable: false);
        try
        {
            var result = await client.DetectDocumentTextAsync(new()
            {
                Document = new Document { Bytes = bytes }
            }, cancellationToken);
            return (result.Blocks ?? [])
                .Where(block => block.BlockType == BlockType.LINE && !string.IsNullOrWhiteSpace(block.Text))
                .OrderBy(block => block.Geometry?.BoundingBox?.Top)
                .Select(block =>
                {
                    var box = block.Geometry?.BoundingBox;
                    return new OcrLayoutLine(block.Text, box?.Left ?? 0, box?.Top ?? 0,
                        box?.Width ?? 0, box?.Height ?? 0)
                    {
                        TopEdgeSlope = TopEdgeSlope(block.Geometry?.Polygon)
                    };
                }).ToArray();
        }
        catch (AmazonServiceException)
        {
            return null;
        }
        catch (AmazonClientException)
        {
            return null;
        }
    }

    private static float? TopEdgeSlope(IReadOnlyList<Point>? polygon)
    {
        if (polygon is not { Count: >= 2 } || polygon[0].X is not { } left ||
            polygon[1].X is not { } right || polygon[0].Y is not { } topLeft ||
            polygon[1].Y is not { } topRight || right - left < .1f)
        {
            return null;
        }

        var slope = (topRight - topLeft) / (right - left);
        return float.IsFinite(slope) ? slope : null;
    }
}
