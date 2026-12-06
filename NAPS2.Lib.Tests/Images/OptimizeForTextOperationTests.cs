using NAPS2.Sdk.Tests;
using NAPS2.Sdk.Tests.Images;
using Xunit;

namespace NAPS2.Lib.Tests.Images;

public class OptimizeForTextOperationTests : ContextualTests
{
    [Fact]
    public void ReceiptOnLid()
    {
        // A white receipt in the top-left corner of a flatbed scan, on a white lid (see AutoCropImport): deskewed (it's
        // about 1 degree off), cropped to the receipt, then corrected and made black and white
        var image = LoadImage(ImageResources.autocrop_receipt);

        var transforms = OptimizeForTextOperation.GetTransforms(image, out var result);

        using (result)
        {
            Assert.Equal(4, transforms.Count);
            Assert.InRange(Assert.IsType<RotationTransform>(transforms[0]).Angle, 358.5, 359.5);
            Assert.IsType<CropTransform>(transforms[1]);
            Assert.Equal(new CorrectionTransform(CorrectionMode.Document), transforms[^2]);
            Assert.Equal(new AdaptiveBlackWhiteTransform(0), transforms[^1]);
            Assert.Equal(ImagePixelFormat.BW1, result.PixelFormat);
            // Without deskewing the receipt (by hand) is 942x1262; straightened it's a bit narrower
            Assert.InRange(result.Width, 880, 960);
            Assert.InRange(result.Height, 1240, 1300);

            // Rendering the original with the transforms gives the same image
            using var original = LoadImage(ImageResources.autocrop_receipt);
            using var rendered = original.Clone().PerformAllTransforms(transforms);
            Assert.Equal(result.Width, rendered.Width);
            Assert.Equal(result.Height, rendered.Height);
            Assert.Equal(ImagePixelFormat.BW1, rendered.PixelFormat);
        }
    }

    [Fact]
    public void AlreadyBlackAndWhite()
    {
        // A blank page: nothing to straighten or crop, and already black and white, so only the (no-op) correction and
        // threshold
        using var image = SyntheticImageGenerator.CreateSyntheticImage(ImageContext, ImagePixelFormat.BW1, 600, 800,
            255, null);
        image.SetResolution(100, 100);

        var transforms = OptimizeForTextOperation.GetTransforms(image.Clone(), out var result);

        using (result)
        {
            Assert.Equal(2, transforms.Count);
            Assert.Equal(ImagePixelFormat.BW1, result.PixelFormat);
            Assert.Equal(600, result.Width);
        }
    }
}
