using Eto.Forms;
using NAPS2.EtoForms.Layout;
using NAPS2.EtoForms.Widgets;

namespace NAPS2.EtoForms.Ui;

public class BlackWhiteForm : UnaryImageFormBase
{
    private readonly SliderWithTextBox _thresholdSlider = new();
    private readonly CheckBox _adaptive = C.CheckBox(UiStrings.AdaptiveThreshold);
    // Read when rendering the preview on a background thread, so the check box isn't read there
    private volatile bool _adaptiveValue;

    public BlackWhiteForm(Naps2Config config, UiImageList imageList, ThumbnailController thumbnailController,
        IIconProvider iconProvider) :
        base(config, imageList, thumbnailController)
    {
        IconName = "contrast_high";
        Title = UiStrings.BlackAndWhite;

        EtoPlatform.Current.AttachDpiDependency(this,
            scale => _thresholdSlider.Icon = iconProvider.GetIcon("contrast_high", IconScenario.Inline16, scale));
        Sliders = [_thresholdSlider];
        // BlackWhiteTransform is not commutative with scaling, and the adaptive threshold's window depends on the
        // resolution
        CanScaleWorkingImage = false;

        _adaptiveValue = Config.Get(c => c.BlackWhiteAdaptive);
        _adaptive.Checked = _adaptiveValue;
        _adaptive.CheckedChanged += (_, _) =>
        {
            _adaptiveValue = _adaptive.IsChecked();
            Config.User.Set(c => c.BlackWhiteAdaptive, _adaptiveValue);
            UpdatePreviewBox();
        };
    }

    protected override LayoutElement CreateControls()
    {
        return L.Column(
            _adaptive,
            _thresholdSlider,
            ApplyToSelectedControl
        );
    }

    protected override List<Transform> Transforms =>
    [
        _adaptiveValue
            ? new AdaptiveBlackWhiteTransform(_thresholdSlider.IntValue)
            : new BlackWhiteTransform(_thresholdSlider.IntValue)
    ];
}
