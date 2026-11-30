using CharacterMapCX.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Documents;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Shapes;

namespace CharacterMap.Controls;

[DependencyProperty<bool>("ToggleIsEnabled", true)]
[DependencyProperty<Visibility>("OptionsVisibility", Visibility.Visible)]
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
    private ToggleSwitch _ascentToggle;
    private ToggleSwitch _capHeightToggle;
    private ToggleSwitch _descentToggle;
    private ToggleSwitch _xHeightToggle;
    private ToggleSwitch _advanceBoundsToggle;
    private ToggleSwitch _inkBoundsToggle;

    public GlyphBoundsSelector()
    {
        TemplateSettings = new();
        this.DefaultStyleKey = typeof(GlyphBoundsSelector);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _ascentToggle = GetTemplateChild("AscentToggle") as ToggleSwitch;
        _capHeightToggle = GetTemplateChild("CapHeightToggle") as ToggleSwitch;
        _descentToggle = GetTemplateChild("DescentToggle") as ToggleSwitch;
        _xHeightToggle = GetTemplateChild("XHeightToggle") as ToggleSwitch;
        _advanceBoundsToggle = GetTemplateChild("AdvanceBoundsToggle") as ToggleSwitch;
        _inkBoundsToggle = GetTemplateChild("InkBoundsToggle") as ToggleSwitch;
        UpdateToggleBrushes(Options);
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
        }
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
