namespace Commons.Infrastructure.Ocr.Models;

public sealed record OcrLayoutLine(string Text, float Left, float Top, float Width, float Height)
{
    /// <summary>Pendiente del borde superior en las coordenadas normalizadas de la imagen.</summary>
    public float? TopEdgeSlope { get; init; }
}
