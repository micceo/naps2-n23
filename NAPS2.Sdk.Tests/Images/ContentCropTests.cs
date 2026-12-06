using NAPS2.Images.Bitwise;
using NAPS2.Scan;
using NAPS2.Scan.Internal;
using Xunit;
using static NAPS2.Sdk.Tests.Images.SyntheticImageGenerator;

namespace NAPS2.Sdk.Tests.Images;

/// <summary>
/// Tests for ContentCropImageOp and the AutoCropper modes, on an A4 at 100 dpi (827x1169). At 100 dpi the limits are:
/// gap 25 mm = 98 px, margin 4 mm = 16 px, max content width 105 mm = 413 px.
/// </summary>
public class ContentCropTests : ContextualTests
{
    private const int W = 827;
    private const int H = 1169;
    private const int DPI = 100;
    private const int MARGIN = 16;
    private const int TOLERANCE = 1;
    // The scanner background, as a Canon MF633/635 delivers it in grayscale: paper and lid are both exactly this.
    private const int CLIPPED_WHITE = 254;

    [Theory]
    [MemberData(nameof(AllFormats))]
    public void NarrowContentIsCropped(ImagePixelFormat pixelFormat)
    {
        // A receipt-sized block of "text" (64 mm wide)
        var image = Create(pixelFormat, image => FillRect(image, 400, 100, 650, 900, 0));

        var op = Detect(image);

        AssertBounds(op, 400 - MARGIN, 100 - MARGIN, W - 650 - MARGIN, H - 900 - MARGIN);
    }

    [Theory]
    [MemberData(nameof(AllFormats))]
    public void WideContentIsNotCropped(ImagePixelFormat pixelFormat)
    {
        // 127 mm wide, i.e. a page
        var image = Create(pixelFormat, image => FillRect(image, 100, 100, 600, 900, 0));

        var op = Detect(image);

        AssertBounds(op, 0, 0, 0, 0);
    }

    [Theory]
    [MemberData(nameof(AllFormats))]
    public void ChunksFarApartAreWide(ImagePixelFormat pixelFormat)
    {
        // Two columns of text, each narrow, but together wider than half an A4
        var image = Create(pixelFormat, image =>
        {
            FillRect(image, 100, 100, 250, 900, 0);
            FillRect(image, 600, 100, 750, 900, 0);
        });

        var op = Detect(image);

        AssertBounds(op, 0, 0, 0, 0);
    }

    [Theory]
    [MemberData(nameof(AllFormats))]
    public void SmallGapsAreBridged(ImagePixelFormat pixelFormat)
    {
        // A gap of 60 px (15 mm) between two parts of the content, horizontally and vertically
        var image = Create(pixelFormat, image =>
        {
            FillRect(image, 400, 100, 500, 400, 0);
            FillRect(image, 560, 460, 650, 900, 0);
        });

        var op = Detect(image);

        AssertBounds(op, 400 - MARGIN, 100 - MARGIN, W - 650 - MARGIN, H - 900 - MARGIN);
    }

    [Theory]
    [MemberData(nameof(AllFormats))]
    public void IgnoresDust(ImagePixelFormat pixelFormat)
    {
        var image = Create(pixelFormat, image =>
        {
            FillRect(image, 400, 100, 650, 900, 0);
            FillRect(image, 50, 1100, 53, 1103, 0);
            FillRect(image, 780, 20, 783, 23, 0);
            FillRect(image, 500, 1100, 503, 1103, 0);
        });

        var op = Detect(image);

        AssertBounds(op, 400 - MARGIN, 100 - MARGIN, W - 650 - MARGIN, H - 900 - MARGIN);
    }

    [Theory]
    [MemberData(nameof(AllFormats))]
    public void BlankImage(ImagePixelFormat pixelFormat)
    {
        var image = Create(pixelFormat);

        var op = Detect(image);

        AssertBounds(op, 0, 0, 0, 0);
        Assert.Equal(0, op.ContentWidthMm);
    }

    [Theory]
    [MemberData(nameof(AllFormats))]
    public void LightContentIsNotInk(ImagePixelFormat pixelFormat)
    {
        // Lighter than the ink level (160), e.g. show-through from the back of the page
        var image = Create(pixelFormat, image => FillRect(image, 400, 100, 650, 900, 200));

        var op = Detect(image);

        AssertBounds(op, 0, 0, 0, 0);
    }

    [Fact]
    public void ContentAtImageEdgeIsClamped()
    {
        // A receipt in the corner of the glass: no room for the margin on two sides
        var image = Create(ImagePixelFormat.Gray8, image => FillRect(image, 0, 0, 250, 800, 0));

        var op = Detect(image);

        AssertBounds(op, 0, 0, W - 250 - MARGIN, H - 800 - MARGIN);
    }

    [Fact]
    public void RequiresResolution()
    {
        Assert.Throws<ArgumentException>(() => new ContentCropImageOp(0, 0));
    }

    [Fact]
    public void AutoModeFallsBackToContent()
    {
        // No paper edge to find: paper and lid are the same white
        var image = Create(ImagePixelFormat.Gray8, DrawReceiptText);

        var crop = AutoCropper.GetCropTransform(image, AutoCropMode.Auto, PaperSource.Flatbed);

        Assert.NotNull(crop);
        Assert.InRange(crop.Left, 400 - MARGIN - TOLERANCE, 400 - MARGIN + TOLERANCE);
        Assert.InRange(crop.Right, W - TEXT_RIGHT - MARGIN - TOLERANCE, W - TEXT_RIGHT - MARGIN + TOLERANCE);
    }

    [Fact]
    public void AutoModeFallsBackToContentWithUnknownSource()
    {
        // E.g. an imported image
        var image = Create(ImagePixelFormat.Gray8, DrawReceiptText);

        Assert.NotNull(AutoCropper.GetCropTransform(image, AutoCropMode.Auto, null));
    }

    [Theory]
    [InlineData(PaperSource.Feeder)]
    [InlineData(PaperSource.Duplex)]
    public void AutoModeDoesntUseContentForFeeder(PaperSource paperSource)
    {
        var image = Create(ImagePixelFormat.Gray8, DrawReceiptText);

        Assert.Null(AutoCropper.GetCropTransform(image, AutoCropMode.Auto, paperSource));
    }

    [Fact]
    public void EdgeModeDoesntUseContent()
    {
        var image = Create(ImagePixelFormat.Gray8, DrawReceiptText);

        Assert.Null(AutoCropper.GetCropTransform(image, AutoCropMode.Edge, PaperSource.Flatbed));
    }

    [Fact]
    public void ContentModeUsedForFeeder()
    {
        // An explicit Content mode isn't limited to the flatbed
        var image = Create(ImagePixelFormat.Gray8, DrawReceiptText);

        Assert.NotNull(AutoCropper.GetCropTransform(image, AutoCropMode.Content, PaperSource.Feeder));
    }

    [Fact]
    public void AutoModePrefersEdge()
    {
        // A white page on a black background, with narrow content: the edge (the page) wins over the content
        var image = Create(ImagePixelFormat.Gray8, image =>
        {
            DrawPage(image, 100, 100, 700, 1000, 255);
            FillRect(image, 400, 300, 500, 600, 0);
        }, background: 0);

        var crop = AutoCropper.GetCropTransform(image, AutoCropMode.Auto, PaperSource.Flatbed);

        Assert.NotNull(crop);
        Assert.InRange(crop.Left, 100 - 3, 100 + 3);
        Assert.InRange(crop.Right, W - 700 - 3, W - 700 + 3);
    }

    // The right end of the text drawn by DrawReceiptText (exclusive)
    private const int TEXT_RIGHT = 630;

    /// <summary>
    /// Draws receipt-like text: "words" 30x4 px, 10 px apart, in lines 16 px apart, from (400, 100) to (630, 888). A
    /// solid block wouldn't do, since EdgeDetectionImageOp would see it as a dark page and crop to it.
    /// </summary>
    private static void DrawReceiptText(IMemoryImage image)
    {
        for (int y = 100; y + 4 <= 900; y += 16)
        {
            for (int x = 400; x + 30 <= TEXT_RIGHT; x += 40)
            {
                FillRect(image, x, y, x + 30, y + 4, 0);
            }
        }
    }

    private IMemoryImage Create(ImagePixelFormat pixelFormat, Action<IMemoryImage> draw = null,
        int background = CLIPPED_WHITE)
    {
        var image = CreateSyntheticImage(ImageContext, pixelFormat, W, H, background, draw);
        image.SetResolution(DPI, DPI);
        return image;
    }

    private static ContentCropImageOp Detect(IMemoryImage image)
    {
        var op = new ContentCropImageOp(image.HorizontalResolution, image.VerticalResolution);
        op.Perform(image);
        return op;
    }

    private static void AssertBounds(ContentCropImageOp op, int left, int top, int right, int bottom)
    {
        Assert.InRange(op.Left, left - TOLERANCE, left + TOLERANCE);
        Assert.InRange(op.Top, top - TOLERANCE, top + TOLERANCE);
        Assert.InRange(op.Right, right - TOLERANCE, right + TOLERANCE);
        Assert.InRange(op.Bottom, bottom - TOLERANCE, bottom + TOLERANCE);
    }

    public static IEnumerable<object[]> AllFormats =
    [
        new object[] { ImagePixelFormat.ARGB32 },
        new object[] { ImagePixelFormat.RGB24 },
        new object[] { ImagePixelFormat.Gray8 },
        new object[] { ImagePixelFormat.BW1 }
    ];
}
