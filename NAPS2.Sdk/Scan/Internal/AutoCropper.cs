using NAPS2.Images.Bitwise;

namespace NAPS2.Scan.Internal;

/// <summary>
/// Finds the crop for ScanOptions.AutoCrop with the given AutoCropMode. Shared by scanning (RemotePostProcessor) and
/// the console's import post-processing.
/// </summary>
internal static class AutoCropper
{
    /// <summary>
    /// Returns the crop transform for the image, or null if it shouldn't be cropped.
    /// </summary>
    /// <param name="image">The image to crop, with any earlier transforms (e.g. deskewing) applied.</param>
    /// <param name="mode">How to find what to crop to.</param>
    /// <param name="paperSource">The paper source the image was scanned from, or null if not known (e.g. an imported
    /// image). In Auto mode the content fallback isn't used for a feeder.</param>
    public static CropTransform? GetCropTransform(IMemoryImage image, AutoCropMode mode, PaperSource? paperSource)
    {
        if (mode is AutoCropMode.Auto or AutoCropMode.Edge)
        {
            var edgeOp = new EdgeDetectionImageOp();
            edgeOp.Perform(image);
            if (edgeOp.Left != 0 || edgeOp.Top != 0 || edgeOp.Right != 0 || edgeOp.Bottom != 0)
            {
                return new CropTransform(edgeOp.Left, edgeOp.Right, edgeOp.Top, edgeOp.Bottom,
                    image.Width, image.Height);
            }
            if (mode == AutoCropMode.Edge || paperSource is PaperSource.Feeder or PaperSource.Duplex)
            {
                return null;
            }
        }

        // The content limits are in millimeters, so the resolution needs to be known
        if (image.HorizontalResolution <= 0 || image.VerticalResolution <= 0)
        {
            return null;
        }
        var contentOp = new ContentCropImageOp(image.HorizontalResolution, image.VerticalResolution);
        contentOp.Perform(image);
        if (contentOp.Left != 0 || contentOp.Top != 0 || contentOp.Right != 0 || contentOp.Bottom != 0)
        {
            return new CropTransform(contentOp.Left, contentOp.Right, contentOp.Top, contentOp.Bottom,
                image.Width, image.Height);
        }
        return null;
    }
}
