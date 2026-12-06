namespace NAPS2.Images.Bitwise;

/// <summary>
/// Crops a scan to its content (the ink) when the content is clearly narrower than a page, e.g. a receipt on a
/// flatbed. The results are the number of pixels to crop from each side, with the same semantics as CropTransform;
/// all zero if the image shouldn't be cropped.
///
/// Unlike EdgeDetectionImageOp this doesn't need to see the paper's edge. Some scanners make that impossible: e.g. a
/// Canon MF633/635 in grayscale clips both the paper and the lid to exactly the same white (254), with no shadow
/// along the paper's edge. The trade-offs are that very light content (e.g. a faint logo) along the paper's edge
/// can end up outside the crop, and that a full page whose content is narrower than MAX_CONTENT_WIDTH_MM (e.g. a
/// single narrow column) is cropped too.
/// </summary>
internal class ContentCropImageOp : UnaryBitwiseImageOp
{
    // Luma (0-255) below which a pixel counts as ink. Dark enough that dust on the glass and the light gray of the
    // scan background don't count, light enough for faded receipts. Black & white images (0/255) aren't affected.
    private const int INK_LEVEL = 160;
    // Ink separated by gaps up to this size belongs to the same chunk.
    private const double MAX_GAP_MM = 25;
    // Chunks with less than this fraction of the ink (e.g. specks of dust far from the content) are ignored.
    private const double MIN_CHUNK_FRACTION = 0.005;
    // Content at least this wide (half an A4) is a page, not e.g. a receipt (57-80 mm) or a business card (85 mm), and
    // isn't cropped. A sparse A4 letter almost always has lines wider than this.
    private const double MAX_CONTENT_WIDTH_MM = 105;
    // The margin left around the content.
    private const double MARGIN_MM = 4;

    private readonly double _dpiX;
    private readonly double _dpiY;
    private int _w;
    private int _h;
    private bool _invertY;
    // Whether each pixel is ink, indexed by [y * w + x] in the image data's row order
    private bool[] _ink = null!;

    /// <param name="dpiX">The horizontal resolution of the image, used to convert the limits from millimeters.</param>
    /// <param name="dpiY">The vertical resolution of the image.</param>
    public ContentCropImageOp(double dpiX, double dpiY)
    {
        if (dpiX <= 0 || dpiY <= 0)
        {
            throw new ArgumentException("The image resolution must be known for content-based cropping.");
        }
        _dpiX = dpiX;
        _dpiY = dpiY;
    }

    protected override LockMode LockMode => LockMode.ReadOnly;

    /// <summary>
    /// The number of pixels to crop from the left side.
    /// </summary>
    public int Left { get; private set; }

    /// <summary>
    /// The number of pixels to crop from the top side.
    /// </summary>
    public int Top { get; private set; }

    /// <summary>
    /// The number of pixels to crop from the right side.
    /// </summary>
    public int Right { get; private set; }

    /// <summary>
    /// The number of pixels to crop from the bottom side.
    /// </summary>
    public int Bottom { get; private set; }

    /// <summary>
    /// The width of the content in millimeters, or 0 if no content was found.
    /// </summary>
    public double ContentWidthMm { get; private set; }

    protected override void ValidateCore(BitwiseImageData data)
    {
    }

    protected override void StartCore(BitwiseImageData data)
    {
        _w = data.w;
        _h = data.h;
        _invertY = data.invertY;
        _ink = new bool[_w * _h];
    }

    protected override void PerformCore(BitwiseImageData data, int partStart, int partEnd)
    {
        if (!(data.bytesPerPixel is 1 or 3 or 4 || data.bitsPerPixel == 1))
        {
            throw new InvalidOperationException("Unsupported pixel format");
        }
        var luma = new int[_w];
        for (int y = partStart; y < partEnd; y++)
        {
            EdgeDetectionImageOp.ReadLumaRow(data, y, luma, 0, _w);
            int row = y * _w;
            for (int x = 0; x < _w; x++)
            {
                _ink[row + x] = luma[x] < INK_LEVEL;
            }
        }
    }

    protected override void FinishCore()
    {
        int w = _w, h = _h;
        var cols = new long[w];
        long total = 0;
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                if (_ink[row + x])
                {
                    cols[x]++;
                    total++;
                }
            }
        }
        if (total == 0) return;

        var xRange = Extent(cols, MmToPixels(MAX_GAP_MM, _dpiX), (long) Math.Ceiling(total * MIN_CHUNK_FRACTION));
        if (xRange == null) return;
        ContentWidthMm = (xRange.Value.end - xRange.Value.start) / _dpiX * 25.4;
        if (ContentWidthMm >= MAX_CONTENT_WIDTH_MM) return;

        // The rows are only counted within the content's columns, so dust beside the content doesn't extend it
        var rows = new long[h];
        long inBand = 0;
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = xRange.Value.start; x < xRange.Value.end; x++)
            {
                if (_ink[row + x])
                {
                    rows[y]++;
                    inBand++;
                }
            }
        }
        var yRange = Extent(rows, MmToPixels(MAX_GAP_MM, _dpiY), (long) Math.Ceiling(inBand * MIN_CHUNK_FRACTION));
        if (yRange == null) return;

        int marginX = MmToPixels(MARGIN_MM, _dpiX);
        int marginY = MmToPixels(MARGIN_MM, _dpiY);
        int left = Math.Max(0, xRange.Value.start - marginX);
        int right = Math.Max(0, w - xRange.Value.end - marginX);
        int top = Math.Max(0, yRange.Value.start - marginY);
        int bottom = Math.Max(0, h - yRange.Value.end - marginY);
        if (_invertY)
        {
            (top, bottom) = (bottom, top);
        }
        Left = left;
        Right = right;
        Top = top;
        Bottom = bottom;
    }

    private static int MmToPixels(double mm, double dpi) => (int) Math.Round(mm / 25.4 * dpi);

    // Splits the profile into chunks (ink separated by gaps up to maxGap) and returns the range from the first to the
    // last (exclusive) chunk with at least minMass ink, or null if there's none.
    private static (int start, int end)? Extent(long[] profile, int maxGap, long minMass)
    {
        int first = -1, last = -1;
        int start = -1, end = -1;
        long mass = 0;
        for (int i = 0; i <= profile.Length; i++)
        {
            bool ink = i < profile.Length && profile[i] > 0;
            if (start >= 0 && (i == profile.Length || ink && i - end > maxGap))
            {
                if (mass >= minMass)
                {
                    if (first < 0) first = start;
                    last = end;
                }
                start = -1;
            }
            if (ink)
            {
                if (start < 0)
                {
                    start = i;
                    mass = 0;
                }
                end = i;
                mass += profile[i];
            }
        }
        return first < 0 ? null : (first, last + 1);
    }
}
