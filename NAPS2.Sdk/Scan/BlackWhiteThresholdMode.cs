namespace NAPS2.Scan;

/// <summary>
/// Determines how ScanOptions.BlackWhiteThreshold is applied when BitDepth is BlackAndWhite.
/// </summary>
public enum BlackWhiteThresholdMode
{
    /// <summary>
    /// The default: currently the same as Adaptive. (In upstream NAPS2 and before this fork's adaptive mode, Auto meant
    /// Native if the scanner supports it, otherwise Software.)
    /// </summary>
    Auto,

    /// <summary>
    /// Always use the scanner/driver's native threshold capability. Falls back to Software (with a logged
    /// warning) if the driver doesn't support it.
    /// </summary>
    Native,

    /// <summary>
    /// Always scan in grayscale and apply the threshold in software, regardless of whether the driver supports a
    /// native threshold capability.
    /// </summary>
    Software,

    /// <summary>
    /// Scan in grayscale and threshold with a local threshold per pixel (Sauvola), after deskewing, auto-cropping and
    /// document correction, so those work on the grayscale image. Thin and faint strokes stay whole and a gray or
    /// uneven background becomes white; not suited to photos (large gray areas become white inside).
    /// BlackWhiteThreshold adjusts the local threshold (0 = none). Only the TWAIN and WIA drivers scan in grayscale
    /// for this; others still deliver the scanner's own black and white image.
    /// </summary>
    Adaptive
}

internal static class BlackWhiteThresholdModeExtensions
{
    /// <summary>
    /// Whether the mode uses the adaptive (Sauvola) threshold.
    /// </summary>
    public static bool IsAdaptive(this BlackWhiteThresholdMode mode) =>
        mode is BlackWhiteThresholdMode.Auto or BlackWhiteThresholdMode.Adaptive;
}
