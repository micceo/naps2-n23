// ReSharper disable AutoPropertyCanBeMadeGetOnly.Local

namespace NAPS2.Images.Transforms;

/// <summary>
/// Converts the image to black and white with an adaptive (local) threshold, Sauvola's method. Unlike
/// BlackWhiteTransform's one global threshold, thin and faint strokes stay whole and an uneven background becomes
/// white, so it's best for text. Not suited to photos (large gray areas become white inside).
/// </summary>
public record AdaptiveBlackWhiteTransform : Transform
{
    public AdaptiveBlackWhiteTransform()
    {
    }

    /// <param name="threshold">An adjustment from -1000 (more white) to +1000 (more black). 0 is plain Sauvola.</param>
    public AdaptiveBlackWhiteTransform(int threshold)
    {
        Threshold = threshold;
    }

    public int Threshold { get; private set; }
}
