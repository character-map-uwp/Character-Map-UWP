using CharacterMap.Controls;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Data;

namespace CharacterMap.Helpers;

[Bindable]
public class TitleBarHelper : DependencyObject
{
    public static UIElement GetDefaultTitleBar(DependencyObject obj)
    {
        return (UIElement)obj.GetValue(DefaultTitleBarProperty);
    }

    public static void SetDefaultTitleBar(DependencyObject obj, UIElement value)
    {
        obj.SetValue(DefaultTitleBarProperty, value);
    }

    public static readonly DependencyProperty DefaultTitleBarProperty =
        DependencyProperty.RegisterAttached("DefaultTitleBar", typeof(UIElement), typeof(TitleBarHelper), new PropertyMetadata(null));

    private static UIElement GetCurrentTitleBar(DependencyObject obj) => (UIElement)obj?.GetValue(CurrentTitleBarProperty);

    private static void SetCurrentTitleBar(DependencyObject obj, UIElement value) => obj.SetValue(CurrentTitleBarProperty, value);

    private static readonly DependencyProperty CurrentTitleBarProperty =
        DependencyProperty.RegisterAttached("CurrentTitleBar", typeof(UIElement), typeof(TitleBarHelper), new PropertyMetadata(null));



    internal static void SetTitle(string name)
    {
        name = ApplicationView.GetForCurrentView().Title = name ?? string.Empty;
        WeakReferenceMessenger.Default.Send(name, "TitleUpdated");
    }

    internal static string GetTitle()
    {
        return ApplicationView.GetForCurrentView().Title;
    }

    internal static void SetTitleBar(UIElement e)
    {
        SetDefaultTitleBar(Window.Current.Content, e);
        SetCurrentTitleBar(Window.Current.Content, e);

        if (e is XamlTitleBar bar)
        {
            UIElement dragElement = bar.GetDragElement();
            if (dragElement is not null)
                dragElement.IsHitTestVisible = true;
            Window.Current.SetTitleBar(null);
            Window.Current.SetTitleBar(dragElement);
        }
        else
            Window.Current.SetTitleBar(e);
    }

    internal static void SetTranisentTitleBar(FrameworkElement e)
    {
        if (GetDefaultTitleBar(Window.Current.Content) is XamlTitleBar bar)
            bar.IsDragTarget = e == bar;

        SetCurrentTitleBar(Window.Current.Content, e);
        Window.Current.SetTitleBar(e);
    }

    internal static void RestoreDefaultTitleBar(UIElement expectedCurrent = null)
    {
        if (expectedCurrent is not null && GetCurrentTitleBar(Window.Current.Content) != expectedCurrent)
            return;

        if (GetDefaultTitleBar(Window.Current.Content) is XamlTitleBar bar)
        {
            bar.IsDragTarget = true;
            if (bar.GetDragElement() is UIElement dragElement)
                dragElement.IsHitTestVisible = true;
        }

        SetTitleBar(GetDefaultTitleBar(Window.Current.Content));
    }
}
