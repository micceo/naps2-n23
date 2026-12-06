namespace NAPS2.Images.Bitwise;

/// <summary>
/// Thresholds a grayscale (Gray8) image to black and white in place, with a local (adaptive) threshold per pixel:
/// Sauvola's method, T = m * (1 + k * (s / R - 1)), where m and s are the mean and standard deviation in a window
/// around the pixel. Pixels lighter than T become white (255), the rest black (0).
///
/// Compared to one global threshold, thin and faint strokes (e.g. thermal paper receipts) stay whole, and a gray or
/// uneven background becomes white. Large uniform gray areas (wider than the window) become white inside, so this
/// isn't suited to photos.
///
/// Use Binarize to get a black and white (BW1) image from any image.
/// </summary>
internal class SauvolaImageOp : UnaryBitwiseImageOp
{
    // The window is 81 px at 300 dpi (about 7 mm), scaled with the resolution. These values come from a comparison on
    // a thermal paper receipt (46 fields that had to be exactly right after OCR): Sauvola with this window and k got
    // 31/46, the scanner's own threshold and global (Otsu) thresholds 25-26/46.
    private const double WINDOW_AT_300_DPI = 81;
    private const int MIN_WINDOW = 15;
    private const double K = 0.2;
    // The dynamic range of the standard deviation (half the luma range)
    private const double R = 128;
    // The most the threshold adjustment scales the local threshold by
    private const double MAX_ADJUSTMENT = 0.2;

    private readonly int _window;
    private readonly double _scale;
    private byte[] _gray = null!;

    /// <param name="dpi">The resolution of the image, used to scale the window. 300 if not known.</param>
    /// <param name="threshold">An adjustment in the same range as the global threshold, -1000 (more white) to
    /// +1000 (more black). 0 is plain Sauvola; +/-1000 scales the local threshold by +/-20 %. (Scaling rather than
    /// shifting keeps uniform white areas white: their threshold is only 20 % below white.)</param>
    public SauvolaImageOp(double dpi, int threshold)
    {
        if (dpi <= 0) dpi = 300;
        int window = (int) Math.Round(WINDOW_AT_300_DPI * dpi / 300);
        window = Math.Max(window, MIN_WINDOW);
        if (window % 2 == 0) window++;
        _window = window;
        _scale = 1 + Math.Max(-1000, Math.Min(1000, threshold)) * MAX_ADJUSTMENT / 1000;
    }

    /// <summary>
    /// Returns a black and white (BW1) copy of the image, thresholded with Sauvola. The image isn't disposed. A black
    /// and white image is just copied.
    /// </summary>
    /// <param name="image">The image to threshold, in any pixel format.</param>
    /// <param name="threshold">See the constructor.</param>
    public static IMemoryImage Binarize(IMemoryImage image, int threshold)
    {
        if (image.PixelFormat == ImagePixelFormat.BW1)
        {
            return image.Clone();
        }
        var gray = image.CopyWithPixelFormat(ImagePixelFormat.Gray8);
        new SauvolaImageOp(image.HorizontalResolution, threshold).Perform(gray);
        // The image is now only 0 and 255, so the global threshold just packs it into 1 bit per pixel
        return gray.PerformTransform(new BlackWhiteTransform());
    }

    // The window is computed sequentially from running column sums (memory grows with the width, not the area as
    // with integral images, which would need several GB at 1200 dpi), so the image is processed in one partition.
    protected override int GetPartitionCount(BitwiseImageData data) => 1;

    protected override void ValidateCore(BitwiseImageData data)
    {
        if (data.bytesPerPixel != 1)
        {
            throw new InvalidOperationException("Sauvola thresholding needs a grayscale (Gray8) image.");
        }
    }

    protected override unsafe void StartCore(BitwiseImageData data)
    {
        // The window needs the original values of rows that have already been thresholded, so keep a copy
        int w = data.w, h = data.h;
        _gray = new byte[w * h];
        for (int y = 0; y < h; y++)
        {
            var row = data.ptr + data.stride * y;
            for (int x = 0; x < w; x++)
            {
                int v = *(row + x);
                _gray[y * w + x] = (byte) (data.invertColorSpace ? 255 - v : v);
            }
        }
    }

    protected override unsafe void PerformCore(BitwiseImageData data, int partStart, int partEnd)
    {
        int w = data.w, h = data.h;
        int r = _window / 2;
        var gray = _gray;
        var colSum = new long[w];
        var colSq = new long[w];
        var pre = new long[w + 1];
        var preSq = new long[w + 1];
        byte white = (byte) (data.invertColorSpace ? 0 : 255);
        byte black = (byte) (255 - white);

        // The rows currently included in the column sums
        int top = 0, bottom = -1;
        for (int y = 0; y < h; y++)
        {
            int y0 = Math.Max(0, y - r);
            int y1 = Math.Min(h - 1, y + r);
            while (bottom < y1)
            {
                bottom++;
                int o = bottom * w;
                for (int x = 0; x < w; x++)
                {
                    int v = gray[o + x];
                    colSum[x] += v;
                    colSq[x] += v * v;
                }
            }
            while (top < y0)
            {
                int o = top * w;
                for (int x = 0; x < w; x++)
                {
                    int v = gray[o + x];
                    colSum[x] -= v;
                    colSq[x] -= v * v;
                }
                top++;
            }
            for (int x = 0; x < w; x++)
            {
                pre[x + 1] = pre[x] + colSum[x];
                preSq[x + 1] = preSq[x] + colSq[x];
            }

            int rows = y1 - y0 + 1;
            int src = y * w;
            var dst = data.ptr + data.stride * y;
            for (int x = 0; x < w; x++)
            {
                int x0 = Math.Max(0, x - r);
                int x1 = Math.Min(w - 1, x + r);
                double n = (double) rows * (x1 - x0 + 1);
                double mean = (pre[x1 + 1] - pre[x0]) / n;
                double variance = (preSq[x1 + 1] - preSq[x0]) / n - mean * mean;
                double sd = variance > 0 ? Math.Sqrt(variance) : 0;
                double threshold = mean * (1 + K * (sd / R - 1)) * _scale;
                // "Lighter than" (not "at least") so that solid black areas (m = 0, T = 0) stay black
                *(dst + x) = gray[src + x] > threshold ? white : black;
            }
        }
    }

    protected override void FinishCore()
    {
        _gray = null!;
    }
}
