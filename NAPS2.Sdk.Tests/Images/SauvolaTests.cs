using NAPS2.Images.Bitwise;
using NAPS2.Sdk.Tests.Asserts;
using Xunit;
using static NAPS2.Sdk.Tests.Images.SyntheticImageGenerator;

namespace NAPS2.Sdk.Tests.Images;

public class SauvolaTests : ContextualTests
{
    private const int W = 400;
    private const int H = 300;

    [Fact]
    public void FaintTextOnGrayBackground()
    {
        // A global threshold at the middle (128) makes all of this white; Sauvola keeps the strokes
        var image = Create(200, image =>
        {
            FillRect(image, 100, 100, 300, 104, 160);
            FillRect(image, 100, 150, 104, 250, 160);
        });

        using var bw = SauvolaImageOp.Binarize(image, 0);

        Assert.Equal(ImagePixelFormat.BW1, bw.PixelFormat);
        Assert.True(IsBlack(bw, 200, 102));
        Assert.True(IsBlack(bw, 102, 200));
        Assert.False(IsBlack(bw, 200, 50));
        Assert.False(IsBlack(bw, 200, 125));
    }

    [Fact]
    public void UnevenBackgroundBecomesWhite()
    {
        // Background darkening from 250 to 140 across the page (e.g. a shadow), with dark text throughout
        var image = Create(250, image =>
        {
            for (int x = 0; x < W; x += 10)
            {
                FillRect(image, x, 0, x + 10, H, 250 - x * 110 / W);
            }
            FillRect(image, 20, 140, 380, 144, 40);
        });

        using var bw = SauvolaImageOp.Binarize(image, 0);

        for (int x = 25; x < 380; x += 50)
        {
            Assert.False(IsBlack(bw, x, 60), $"Background at x={x} should be white");
            Assert.True(IsBlack(bw, x, 142), $"Text at x={x} should be black");
        }
    }

    [Fact]
    public void SolidAreas()
    {
        var image = Create(255, image => FillRect(image, 0, 0, 200, H, 0));

        using var bw = SauvolaImageOp.Binarize(image, 0);

        Assert.True(IsBlack(bw, 100, 150));
        Assert.False(IsBlack(bw, 300, 150));
    }

    [Fact]
    public void ThresholdMakesMoreBlack()
    {
        // A light stroke that plain Sauvola leaves white (on a white background the threshold is just below white,
        // 255 * 0.8 = 204, so 220 is white), but a positive adjustment turns black
        var image = Create(255, image => FillRect(image, 100, 100, 300, 104, 220));

        using var plain = SauvolaImageOp.Binarize(image, 0);
        using var darker = SauvolaImageOp.Binarize(image, 500);
        using var lighter = SauvolaImageOp.Binarize(image, -500);

        Assert.False(IsBlack(plain, 200, 102));
        Assert.True(IsBlack(darker, 200, 102));
        Assert.False(IsBlack(darker, 200, 50));
        Assert.False(IsBlack(lighter, 200, 102));
    }

    [Theory]
    [InlineData(ImagePixelFormat.RGB24)]
    [InlineData(ImagePixelFormat.ARGB32)]
    [InlineData(ImagePixelFormat.Gray8)]
    [InlineData(ImagePixelFormat.BW1)]
    public void AnyPixelFormat(ImagePixelFormat pixelFormat)
    {
        var image = CreateSyntheticImage(ImageContext, pixelFormat, W, H, 255,
            image => FillRect(image, 100, 100, 300, 104, 0));
        image.SetResolution(300, 300);

        using var bw = SauvolaImageOp.Binarize(image, 0);

        Assert.Equal(ImagePixelFormat.BW1, bw.PixelFormat);
        Assert.Equal(W, bw.Width);
        Assert.Equal(H, bw.Height);
        Assert.Equal(300, bw.HorizontalResolution);
        Assert.True(IsBlack(bw, 200, 102));
        Assert.False(IsBlack(bw, 200, 50));
    }

    [Fact]
    public void DoesntDisposeInput()
    {
        var image = Create(255);

        using var bw = SauvolaImageOp.Binarize(image, 0);

        Assert.Equal(W, image.Width);
        using var copy = image.Clone();
    }

    [Fact]
    public void Transform()
    {
        // AdaptiveBlackWhiteTransform does the same as Binarize, as a (revertible) transform
        var image = Create(200, image => FillRect(image, 100, 100, 300, 104, 160));
        using var expected = SauvolaImageOp.Binarize(image, 300);

        using var bw = image.PerformTransform(new AdaptiveBlackWhiteTransform(300));

        Assert.Equal(ImagePixelFormat.BW1, bw.PixelFormat);
        ImageAsserts.Similar(expected, bw, 0);
    }

    private IMemoryImage Create(int background, Action<IMemoryImage> draw = null)
    {
        var image = CreateSyntheticImage(ImageContext, ImagePixelFormat.Gray8, W, H, background, draw);
        image.SetResolution(300, 300);
        return image;
    }

    private static unsafe bool IsBlack(IMemoryImage image, int x, int y)
    {
        using var rgb = image.CopyWithPixelFormat(ImagePixelFormat.RGB24);
        using var lockState = rgb.Lock(LockMode.ReadOnly, out var data);
        var pixel = data.ptr + data.stride * y + data.bytesPerPixel * x;
        return *(pixel + data.rOff) < 128;
    }
}
