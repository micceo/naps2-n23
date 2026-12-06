using NAPS2.Scan;
using NAPS2.Scan.Internal;

namespace NAPS2.Images;

/// <summary>
/// Optimizes images of text documents the same way as a black and white scan with deskew, auto-crop and document
/// correction (see RemotePostProcessor): deskews, crops to the page or its content, corrects the white and black
/// points, and converts to black and white with an adaptive (Sauvola) threshold. Everything is added as transforms,
/// so it can be undone or reset.
/// </summary>
public class OptimizeForTextOperation : OperationBase
{
    public OptimizeForTextOperation()
    {
        AllowCancel = true;
        AllowBackground = true;
    }

    /// <summary>
    /// Gets the transforms that optimize the image for text, in order. Each detection (deskew angle, crop) is done on
    /// the image with the earlier transforms applied.
    /// </summary>
    /// <param name="image">The rendered image. It's disposed.</param>
    /// <param name="result">The image with the returned transforms applied.</param>
    public static List<Transform> GetTransforms(IMemoryImage image, out IMemoryImage result)
    {
        var transforms = new List<Transform>();
        var deskew = Deskewer.GetDeskewTransform(image);
        if (!deskew.IsNull)
        {
            transforms.Add(deskew);
            image = image.PerformTransform(deskew);
        }
        // The paper source isn't known, so the content fallback is used if no paper edge is found
        var crop = AutoCropper.GetCropTransform(image, AutoCropMode.Auto, null);
        if (crop != null)
        {
            transforms.Add(crop);
            image = image.PerformTransform(crop);
        }
        Transform[] finalTransforms =
        [
            new CorrectionTransform(CorrectionMode.Document),
            new AdaptiveBlackWhiteTransform(0)
        ];
        transforms.AddRange(finalTransforms);
        result = image.PerformAllTransforms(finalTransforms);
        return transforms;
    }

    public bool Start(UiImageList imageList, List<UiImage> images, DeskewParams optimizeParams)
    {
        ProgressTitle = MiscResources.OptimizeForTextProgress;
        Status = new OperationStatus
        {
            StatusText = MiscResources.OptimizingForText,
            MaxProgress = images.Count
        };

        RunAsync(async () =>
        {
            var beforeTransforms = new List<TransformState>();
            var afterTransforms = new List<TransformState>();
            var result = await Pipeline.For(images, CancelToken).StepParallel(img =>
            {
                using var processedImage = img.GetClonedImage();
                CancelToken.ThrowIfCancellationRequested();
                var transforms = GetTransforms(processedImage.Render(), out var image);
                using (image)
                {
                    CancelToken.ThrowIfCancellationRequested();
                    var thumbnail = optimizeParams.ThumbnailSize.HasValue
                        ? image.PerformTransform(new ThumbnailTransform(optimizeParams.ThumbnailSize.Value))
                        : null;
                    var before = img.TransformState;
                    img.AddTransforms(transforms, thumbnail);
                    var after = img.TransformState;
                    lock (this)
                    {
                        Status.CurrentProgress += 1;
                    }
                    InvokeStatusChanged();
                    return (before, after);
                }
            }).Run(transformState =>
            {
                beforeTransforms.Add(transformState.before);
                afterTransforms.Add(transformState.after);
            });
            imageList.PushUndoElement(new TransformImagesUndoElement(images, beforeTransforms, afterTransforms));
            return result;
        });

        return true;
    }
}
