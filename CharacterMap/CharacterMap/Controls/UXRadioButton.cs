using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace CharacterMap.Controls;

[DependencyProperty<IconElement>("Icon")]
[DependencyProperty<ThemeIcon>("ThemeIcon")]
public partial class MenuButton : UXRadioButtonBase
{
    public MenuButton()
    {
        Properties.SetStyleKey(this, "DefaultMenuButtonStyle");
        UpdateTheme();
    }

    partial void OnThemeIconChanged(ThemeIcon o, ThemeIcon n)
    {
        if (n is not Core.ThemeIcon.None)
            this.Icon = ThemeIconGlyph.CreateIcon(n);
    }
}

public class UXRadioButton : UXRadioButtonBase
{
    public UXRadioButton()
    {
        Properties.SetStyleKey(this, "DefaultThemeRadioButtonStyle");
    }
}

public class UXRadioButtonsItem : UXRadioButtonBase
{
}


[DependencyProperty<Brush>("PointerOverBrush")]
public abstract partial class UXRadioButtonBase : RadioButton, IThemeableControl
{
    public ThemeHelper _themer;
    public UXRadioButtonBase()
    {
        _themer = new ThemeHelper(this);
    }

    public virtual void UpdateTheme()
    {
        _themer.Update();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (this.Style is null)
            _themer.Update();
        UpdateSelectionStates();
    }

    private void UpdateSelectionStates()
    {
        VisualStateManager.GoToState(this, "Indeterminate", false);
        string state = this.IsChecked switch
        {
            true => "Checked",
            false => "Unchecked",
            _ => "Indeterminate"
        };
        VisualStateManager.GoToState(this, state, false);
    }
}
