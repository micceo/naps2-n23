namespace NAPS2.Scan;

/// <summary>
/// Determines how ScanOptions.AutoCrop finds what to crop to.
/// </summary>
public enum AutoCropMode
{
    /// <summary>
    /// Look for the paper's edge first (Edge). If none is found, fall back to the content (Content), but only when
    /// scanning from the flatbed (or the paper source isn't known), since a feeder delivers whole pages.
    /// </summary>
    Auto,

    /// <summary>
    /// Look for the paper's edge against the scanner background. Needs some contrast between the paper and the
    /// background (e.g. a faint shadow along the edge); some scanners clip both to the same white.
    /// </summary>
    Edge,

    /// <summary>
    /// Crop to the content (the ink) plus a margin, if the content is narrower than half an A4 (105 mm), e.g. a
    /// receipt or a business card. Doesn't need to see the paper's edge, but very light content along the edge can
    /// end up outside the crop.
    /// </summary>
    Content
}
