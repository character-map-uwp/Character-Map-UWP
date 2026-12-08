using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace CharacterMap.Controls;

public sealed class OpenTypeFeatureGroupTemplateSelector : DataTemplateSelector
{
    public DataTemplate ExclusiveGroupTemplate { get; set; }
    public DataTemplate MultiSelectGroupTemplate { get; set; }

    protected override DataTemplate SelectTemplateCore(object item)
        => item is TypographyFeatureGroupModel { IsExclusive: true }
            ? ExclusiveGroupTemplate
            : MultiSelectGroupTemplate;

    protected override DataTemplate SelectTemplateCore(object item, DependencyObject container)
        => SelectTemplateCore(item);
}

public sealed class OpenTypeFeatureOptionTemplateSelector : DataTemplateSelector
{
    public DataTemplate ToggleOptionTemplate { get; set; }
    public DataTemplate IndexedOptionTemplate { get; set; }

    protected override DataTemplate SelectTemplateCore(object item)
        => item is TypographyFeatureOption { IsIndexed: true }
            ? IndexedOptionTemplate
            : ToggleOptionTemplate;

    protected override DataTemplate SelectTemplateCore(object item, DependencyObject container)
        => SelectTemplateCore(item);
}

[DependencyProperty<TypographyFeatureSet>("FeatureSet")]
[DependencyProperty<bool>("ShowHeader", true, nameof(OnShowHeaderChanged))]
[DependencyProperty<Visibility>("HeaderVisibility", Visibility.Visible)]
public sealed partial class OpenTypeFeatureSelector : Control
{
    public OpenTypeFeatureSelector()
    {
        this.DefaultStyleKey = typeof(OpenTypeFeatureSelector);
    }

    private void OnShowHeaderChanged()
        => HeaderVisibility = ShowHeader ? Visibility.Visible : Visibility.Collapsed;
}
