using CharacterMapCX.Controls;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Shapes;

namespace CharacterMap.Controls;

[DependencyProperty<bool>("ToggleIsEnabled", true)]
[DependencyProperty<Visibility>("OptionsVisibility", Visibility.Visible)]
[DependencyProperty<string>("OpacityText", "\"100%\"")]
public partial class GlyphBoundsSelectorTemplateSettings : DependencyObject
{
    public void Update(GlyphBoundsOptions options) 
    {
        ToggleIsEnabled = options?.IsEnabled ?? false;
    }
}

[DependencyProperty<GlyphBoundsOptions>("Options")]
[DependencyProperty<GlyphBoundsSelectorTemplateSettings>("TemplateSettings", IsReadOnly = true)]
public partial class GlyphBoundsSelector : ControlBase
{
    private readonly Debouncer _opacityDebouncer = new();
    private bool _isSyncingOpacity;
    private double _lastAppliedOpacity = 1.0;

    private ToggleSwitch _ascentToggle;
    private ToggleSwitch _capHeightToggle;
    private ToggleSwitch _descentToggle;
    private ToggleSwitch _xHeightToggle;
    private ToggleSwitch _advanceBoundsToggle;
    private ToggleSwitch _inkBoundsToggle;
    private Slider _opacitySlider;

    public GlyphBoundsSelector()
    {
        TemplateSettings = new();
        this.DefaultStyleKey = typeof(GlyphBoundsSelector);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_opacitySlider is not null)
            _opacitySlider.ValueChanged -= OnOpacitySliderValueChanged;

        _ascentToggle = GetTemplateChild("AscentToggle") as ToggleSwitch;
        _capHeightToggle = GetTemplateChild("CapHeightToggle") as ToggleSwitch;
        _descentToggle = GetTemplateChild("DescentToggle") as ToggleSwitch;
        _xHeightToggle = GetTemplateChild("XHeightToggle") as ToggleSwitch;
        _advanceBoundsToggle = GetTemplateChild("AdvanceBoundsToggle") as ToggleSwitch;
        _inkBoundsToggle = GetTemplateChild("InkBoundsToggle") as ToggleSwitch;
        _opacitySlider = GetTemplateChild("OpacitySlider") as Slider;

        if (_opacitySlider is not null)
            _opacitySlider.ValueChanged += OnOpacitySliderValueChanged;

        UpdateToggleBrushes(Options);
        SyncOpacitySliderFromOptions(Options, force: true);
        UpdateVisualStates(Options, useTransitions: false);
    }

    protected override void OnLoaded()
    {
        HookOptions(Options);
    }

    protected override void OnUnloaded()
    {
        if (Options is not null)
            Options.Changed -= OnOptionsValueChanged;
    }

    private void HookOptions(GlyphBoundsOptions options)
    {
        if (!IsActualLoaded)
            return;

        if (options is not null)
        {
            options.Changed -= OnOptionsValueChanged;
            options.Changed += OnOptionsValueChanged;
        }

        TemplateSettings?.Update(options);
        UpdateToggleBrushes(options);
        SyncOpacitySliderFromOptions(options, force: true);
        UpdateVisualStates(options, useTransitions: false);
    }

    partial void OnOptionsChanged(GlyphBoundsOptions o, GlyphBoundsOptions n)
    {
        if (o is not null)
            o.Changed -= OnOptionsValueChanged;

        HookOptions(n);
    }

    private void OnOptionsValueChanged(object sender, object e)
    {
        if (sender is GlyphBoundsOptions options)
        {
            TemplateSettings?.Update(options);
            UpdateToggleBrushes(options);
            SyncOpacitySliderFromOptions(options, force: false);
            UpdateVisualStates(options, useTransitions: true);
        }
    }

    private void UpdateVisualStates(GlyphBoundsOptions options, bool useTransitions)
    {
        string state = options is { IsEnabled: true } ? "MetricsEnabled" : "MetricsDisabled";
        VisualStateManager.GoToState(this, state, useTransitions);
    }

    private void SyncOpacitySliderFromOptions(GlyphBoundsOptions options, bool force)
    {
        double opacity = options is not null ? Math.Clamp(options.Opacity, 0.1, 1.0) : 1.0;
        if (!force && Math.Abs(opacity - _lastAppliedOpacity) < 0.001)
            return;

        _lastAppliedOpacity = opacity;
        double percent = Math.Round(opacity * 100.0);

        if (TemplateSettings is not null)
            TemplateSettings.OpacityText = $"{(int)percent}%";

        if (_opacitySlider is not null)
        {
            _isSyncingOpacity = true;
            try
            {
                _opacitySlider.Value = percent;
            }
            finally
            {
                _isSyncingOpacity = false;
            }
        }
    }

    private void OnOpacitySliderValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (_isSyncingOpacity)
            return;

        double clampedPercent = Math.Clamp(Math.Round(e.NewValue), 10.0, 100.0);
        if (TemplateSettings is not null)
            TemplateSettings.OpacityText = $"{(int)clampedPercent}%";

        double targetOpacity = clampedPercent / 100.0;
        _opacityDebouncer.Debounce(100, () =>
        {
            if (Options is null)
                return;

            _lastAppliedOpacity = targetOpacity;
            Options.Opacity = targetOpacity;
        });
    }

    private void UpdateToggleBrushes(GlyphBoundsOptions options)
    {
        if (options is null)
            return;

        ApplyToggleBrush(_ascentToggle, options.AscentBrush);
        ApplyToggleBrush(_capHeightToggle, options.CapHeightBrush);
        ApplyToggleBrush(_descentToggle, options.DescentBrush);
        ApplyToggleBrush(_xHeightToggle, options.XHeightBrush);
        ApplyToggleBrush(_advanceBoundsToggle, options.AdvanceBoundsBrush);
        ApplyToggleBrush(_inkBoundsToggle, options.InkBoundsBrush);
    }

    private static void ApplyToggleBrush(ToggleSwitch toggle, SolidColorBrush source)
    {
        if (toggle is null || source is null)
            return;

        Color c = source.Color;
        if (c.A > 0)
            c.A = 255;

        SolidColorBrush fill = new(c);
        SolidColorBrush hover = new(c) { Opacity = 0.9 };
        SolidColorBrush pressed = new(c) { Opacity = 0.8 };

        toggle.Resources["ToggleSwitchFillOn"] = fill;
        toggle.Resources["ToggleSwitchFillOnPointerOver"] = hover;
        toggle.Resources["ToggleSwitchFillOnPressed"] = pressed;
        toggle.Resources["ToggleSwitchStrokeOn"] = fill;
        toggle.Resources["ToggleSwitchStrokeOnPointerOver"] = hover;
        toggle.Resources["ToggleSwitchStrokeOnPressed"] = pressed;

        if (toggle.GetFirstDescendantOfType<Shape>(s => s.Name == "SwitchKnobBounds") is Shape knobBounds)
        {
            knobBounds.Fill = fill;
            knobBounds.Stroke = fill;
        }
    }
}
