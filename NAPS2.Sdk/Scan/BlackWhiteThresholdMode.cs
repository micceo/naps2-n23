namespace NAPS2.Scan;

/// <summary>
/// Determines how ScanOptions.BlackWhiteThreshold is applied when BitDepth is BlackAndWhite.
/// </summary>
public enum BlackWhiteThresholdMode
{
    /// <summary>
    /// Use the scanner/driver's native threshold capability if it's supported, otherwise scan in grayscale and
    /// apply the threshold in software.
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
    Software
}
