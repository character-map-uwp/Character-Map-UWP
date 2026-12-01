using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Animation;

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


[DependencyProperty<Brush>("PointerOverBrush", null, nameof(OnPointerOverBrushChanged))]
public abstract partial class UXRadioButtonBase : RadioButton, IThemeableControl
{
    public ThemeHelper _themer;
    private ContentPresenter _presenter;
    private SolidColorBrush _animatedForeground;
    private Storyboard _foregroundStoryboard;

    public UXRadioButtonBase()
    {
        _themer = new ThemeHelper(this);
        this.Checked += UXRadioButtonBase_CheckedChanged;
        this.Unchecked += UXRadioButtonBase_CheckedChanged;
        this.ActualThemeChanged += UXRadioButtonBase_ActualThemeChanged;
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
        _presenter = GetTemplateChild("Presenter") as ContentPresenter;
        UpdateSelectionStates();
        UpdateCheckedForeground(false);
    }

    private void OnPointerOverBrushChanged() => UpdateCheckedForeground(false);

    private void UXRadioButtonBase_CheckedChanged(object sender, RoutedEventArgs e) => UpdateCheckedForeground(true);

    private void UXRadioButtonBase_ActualThemeChanged(FrameworkElement sender, object args) => UpdateCheckedForeground(false);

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

    private void UpdateCheckedForeground(bool animate)
    {
        if (_presenter is null || PointerOverBrush is null)
            return;

        if (_foregroundStoryboard is not null)
        {
            _foregroundStoryboard.Stop();
            _foregroundStoryboard = null;
        }

        bool isChecked = this.IsChecked == true;
        Brush targetBrush = isChecked ? PointerOverBrush : this.Foreground;

        if (animate && ResourceHelper.AllowAnimation && targetBrush is SolidColorBrush targetScb)
        {
            Color fromColor = _presenter.Foreground is SolidColorBrush currentScb
                ? currentScb.Color
                : targetScb.Color;

            if (fromColor != targetScb.Color)
            {
                _animatedForeground ??= new();
                _animatedForeground.Color = fromColor;
                _presenter.Foreground = _animatedForeground;

                ColorAnimation anim = new()
                {
                    To = targetScb.Color,
                    Duration = new(TimeSpan.FromMilliseconds(200)),
                    EasingFunction = new CircleEase() { EasingMode = EasingMode.EaseInOut }
                };

                Storyboard sb = new();
                sb.Children.Add(anim);
                Storyboard.SetTarget(anim, _animatedForeground);
                Storyboard.SetTargetProperty(anim, nameof(SolidColorBrush.Color));

                if (!isChecked)
                {
                    sb.Completed += (s, args) =>
                    {
                        if (ReferenceEquals(_foregroundStoryboard, sb) && this.IsChecked != true)
                            _presenter?.ClearValue(ContentPresenter.ForegroundProperty);
                    };
                }

                _foregroundStoryboard = sb;
                sb.Begin();
                return;
            }
        }

        if (isChecked)
            _presenter.Foreground = PointerOverBrush;
        else
            _presenter.ClearValue(ContentPresenter.ForegroundProperty);
    }
}
