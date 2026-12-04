using Microsoft.Toolkit.Uwp.UI.Controls;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Input.Inking;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Animation;

namespace CharacterMap.Views;

public sealed partial class CalligraphyView : ViewBase, IInAppNotificationPresenter
{
    public CalligraphyViewModel ViewModel { get; private set; }

    public bool IsStandalone { get; set; } = true;

    private InkStrokeContainer _container => Ink.InkPresenter.StrokeContainer;

    public CalligraphyView(CalligraphyViewArgs args)
    {
        this.InitializeComponent();
        ViewModel = new CalligraphyViewModel(args);

        if (DesignMode)
            return;

        ContentRoot.Opacity = 0;

        ViewModel.WindowTitle = Presenter.Title;
    }

    protected override void OnLoading()
    {
        if (IsStandalone is false && ViewModel.Settings.UseMenuNavigationBar)
        {
            Presenter.BackgroundTransition = null;
            Presenter.Background = null;

            if (ResourceHelper.AllowAnimation)
                CompositionFactory.SetupOverlayPanelAnimation(this, true);
        }
    }

    protected override void OnLoaded(object sender, RoutedEventArgs e)
    {
        VisualStateManager.GoToState(this, "NormalState", false);
        VisualStateManager.GoToState(this, "OverlayState", false);

        if (IsStandalone)
        {
            Register<AppNotificationMessage>(OnNotificationMessage);
        }
        else
            Presenter.SetTitleBar();

        Ink.InkPresenter.StrokesCollected -= InkPresenter_StrokesCollected;
        Ink.InkPresenter.StrokesCollected += InkPresenter_StrokesCollected;

        Ink.InkPresenter.StrokesErased -= InkPresenter_StrokesErased;
        Ink.InkPresenter.StrokesErased += InkPresenter_StrokesErased;


        // Pre-create element visuals to ensure animations run
        // properly when requested later
        PresentationRoot.GetElementVisual();
        Guide.GetElementVisual();
        CanvasContainer.GetElementVisual();

        AnimateIn();
    }

    protected override void OnUnloaded(object sender, RoutedEventArgs e)
    {
        base.OnUnloaded(sender, e);

        if (IsStandalone is false)
            Presenter.RestoreTitleBar();

        this.Bindings.StopTracking();
        Ink.InkPresenter.StrokesCollected -= InkPresenter_StrokesCollected;
        Ink.InkPresenter.StrokesErased -= InkPresenter_StrokesErased;

       

        DataContext = null;

        PresentationRoot.Children.Clear();
        HistoryList.ItemsSource = null;

        if (ViewModel is { } vm)
        {
            foreach (var item in vm.Histories)
                item.Thumbnail = null;
            vm.Histories.Clear();
            vm.Clear();
            vm.UnregisterAll();
        }

        ViewModel = null;

        Toolbar.ActiveTool = null;
        Toolbar.TargetInkCanvas = null;
    }

    /// <summary>
    /// Clear the InkCanvas and reset back to the 
    /// default calligraphy pen
    /// </summary>
    private void Reset()
    {
        ViewModel.Clear();

        // This needs to be done on the dispatcher or the 
        // InkButton will not go into the correct VisualState
        this.Enqueue(() =>
        {
            Toolbar.ActiveTool = calligraphyPen;
        }, CoreDispatcherPriority.Low);
    }

    void FocusCanvas()
    {
        // Ensures keyboard shortcuts work (as focus by default falls on the TextBox
        // which will steal keyboard shortcut input)
        if (InputBox.ContainsFocus() || FontSizeSlider.ContainsFocus())
        {
            AddButton.Focus(FocusState.Programmatic);
            AddButton.RemoveFocusEngagement();
        }
    }

    private void InkPresenter_StrokesErased(InkPresenter sender, InkStrokesErasedEventArgs args)
    {
        ViewModel.OnStrokesErased(sender.StrokeContainer, args.Strokes);
        FocusCanvas();
    }

    private void InkPresenter_StrokesCollected(InkPresenter sender, InkStrokesCollectedEventArgs args)
    {
        ViewModel.OnStrokeDrawn(_container, args.Strokes);
        FocusCanvas();
    }

    private void Button_Click(object sender, RoutedEventArgs e)
    {
        if (ViewStates.CurrentState == OverlayState)
            GoToSideBySide();
        else
            GoToOverlay();
    }

    private async void AddHistoryButton_Click(object sender, RoutedEventArgs e)
    {
        if (_container.GetStrokes().Count > 0)
        {
            TryPrepareHistoryAnimation();

            await ViewModel.AddToHistoryAsync();

            // Scroll to the end of the list view to ensure the ConnectedAnimation
            // can play properly
            HistoryList.ScrollIntoView(HistoryList.Items.Last());

            ViewModel.Clear();
        }
    }

    private void HistoryList_ContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        TryAnimateInkIntoHistory(args);
    }

    private void HistoryList_ItemClick(object sender, ItemClickEventArgs e)
    {
        ViewModel.Clear();

        if (e.ClickedItem is CalligraphyHistoryItem h)
        {
            if (ViewModel.AllowAnimation)
                Inker.Opacity = 0;

            // Restore History Item
            _container.AddStrokes(h.GetStrokes());
            if (h.Options is not null)
                ViewModel.Options = h.Options with { Axis = h.Options.Axis?.Copy() };
            ViewModel.FontSize = h.FontSize;
            ViewModel.Text = h.Text;

            // Animate if required
            TryAnimateToInkCanvas(e);
        }

        ViewModel.InkManager.UpdateControls();
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement f && f.DataContext is CalligraphyHistoryItem item)
        {
            ViewModel.Histories.Remove(item);
        }
    }

    private void SaveAsSVG(object sender, RoutedEventArgs e)
    {
        _ = SaveAsync(_container.GetStrokes(), ExportFormat.Svg, _container.BoundingRect);
    }

    private void SaveAsPNG(object sender, RoutedEventArgs e)
    {
        _ = SaveAsync(_container.GetStrokes(), ExportFormat.Png, _container.BoundingRect);
    }

    private void SaveHistoryAsSVG(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement f && f.DataContext is CalligraphyHistoryItem item)
            _ = SaveAsync(item.GetStrokes(), ExportFormat.Svg, item.Bounds);
    }

    private void SaveHistoryAsPNG(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement f && f.DataContext is CalligraphyHistoryItem item)
            _ = SaveAsync(item.GetStrokes(), ExportFormat.Png, item.Bounds);
    }

    private Task SaveAsync(IReadOnlyList<InkStroke> strokes, ExportFormat format, Rect bounds)
    {
        return ViewModel.SaveAsync(strokes, format, bounds);
    }




    /* Notification Helpers */

    public InAppNotification GetNotifier()
    {
        if (NotificationRoot == null)
            this.FindName(nameof(NotificationRoot));

        return DefaultNotification;
    }

    void OnNotificationMessage(AppNotificationMessage msg)
    {
        if (!HasThreadAccess)
            return;

        InAppNotificationHelper.OnMessage(this, msg);
    }




    /* ANIMATION HELPERS */

    #region Animation

    /// <summary>
    /// Animates the page in on first load
    /// </summary>
    private void AnimateIn()
    {
        ContentRoot.Opacity = 1;
        if (ResourceHelper.AllowAnimation is false)
            return;

        int s = 100;
        int o = 110;

        // Title
        CompositionFactory.PlayEntrance(Presenter.GetTitleContainerElement(), s + 30, o);

        // First Row
        CompositionFactory.PlayEntrance(TopRow, s + 113, o);

        // Second Row
        CompositionFactory.PlayEntrance(ContentGrid, s + 200, o);

        // Third Row
        CompositionFactory.PlayEntrance(PresentationRoot, s + 300, o);
    }

    ConnectedAnimation _addHistoryAnim;

    private void TryPrepareHistoryAnimation()
    {
        if (ViewModel.AllowAnimation)
            _addHistoryAnim = ConnectedAnimationService.GetForCurrentView().PrepareToAnimate("ink", Ink);
    }

    private void TryAnimateInkIntoHistory(ContainerContentChangingEventArgs args)
    {
        if (_addHistoryAnim is not null && args.Item == ViewModel.Histories.Last())
        {
            args.ItemContainer.Opacity = 0;
            this.Enqueue(() =>
            {
                args.ItemContainer.Opacity = 1;
                HistoryList.ScrollIntoView(ViewModel.Histories.Last());
                _addHistoryAnim.TryStart(args.ItemContainer);
                _addHistoryAnim = null;
            }, CoreDispatcherPriority.Low);
        }
    }

    private void TryAnimateToInkCanvas(ItemClickEventArgs e)
    {
        if (ViewModel.AllowAnimation)
        {
            ConnectedAnimationService.GetForCurrentView().PrepareToAnimate(
                "ToInk", HistoryList.ContainerFromItem(e.ClickedItem).GetFirstDescendantOfType<Image>())
                    .TryStart(Inker);

            Inker.Opacity = 1;
        }
    }

    #endregion




    /* VISUAL STATE HELPERS */

    #region State Helpers

    private void GoToOverlay()
    {
        VisualStateManager.GoToState(this, nameof(OverlayState), false);

        var gv = Guide.EnableCompositionTranslation().GetElementVisual();
        var iv = CanvasContainer.EnableCompositionTranslation().GetElementVisual();

        if (ViewModel.AllowAnimation)
        {
            var scale = CompositionFactory.CreateScaleAnimation(gv.Compositor);
            gv.WithStandardTranslation().SetImplicitAnimation("Scale", scale);
            iv.WithStandardTranslation().SetImplicitAnimation("Scale", scale);
        }

        gv.SetTranslation(0, 0, 0);
        iv.SetTranslation(0, 0, 0);

        gv.Scale = new System.Numerics.Vector3(1f);
        iv.Scale = new System.Numerics.Vector3(1f);
    }

    async void GoToSideBySide()
    {
        // 0. Go to state & disable swap button
        //    We need to disable because we're doing funky animation things
        SwapButton.IsEnabled = false;

        VisualStateManager.GoToState(this, nameof(SideBySideState), false);

        // 1. Prepare visuals
        var v = PresentationRoot.GetElementVisual();
        var gv = Guide.EnableCompositionTranslation().GetElementVisual();
        var iv = CanvasContainer.EnableCompositionTranslation().GetElementVisual();

        // 2. Prepare implicit animations
        if (ViewModel.AllowAnimation)
        {
            var scale = CompositionFactory.CreateScaleAnimation(gv.Compositor);
            gv.WithStandardTranslation().SetImplicitAnimation("Scale", scale);
            iv.WithStandardTranslation().SetImplicitAnimation("Scale", scale);
        }

        CompositionFactory.StartCentering(gv);
        CompositionFactory.StartCentering(iv);

        // 3. Set scale & translation. If implicit animations applied, these
        //    will cause animations to start playing
        gv.SetTranslation(v.Size.X / -4f, 0, 0);
        iv.SetTranslation(v.Size.X / 4f, 0, 0);

        gv.Scale = new System.Numerics.Vector3(0.5f, 0.5f, 1f);
        iv.Scale = new System.Numerics.Vector3(0.5f, 0.5f, 1f);

        if (ViewModel.AllowAnimation)
            await Task.Delay((int)(CompositionFactory.DefaultOffsetDuration * 1000) + 32);

        // 4. Now enable expression animation for layout. This will stomp over our
        //    translation implicit animations (which is why we do this after the delay)
        gv.StartAnimation(
            gv.CreateExpressionAnimation(CompositionFactory.TRANSLATION)
            .SetExpression("Vector3(-(v.Size.X / 4f), 0, 0)")
            .SetParameter("v", v));

        iv.StartAnimation(
            iv.CreateExpressionAnimation(CompositionFactory.TRANSLATION)
            .SetExpression("Vector3((v.Size.X / 4f), 0, 0)")
            .SetParameter("v", v));

        // 5. Re-enable button to swap
        SwapButton.IsEnabled = true;
    }




    #endregion


}

public partial class CalligraphyView
{
    public static async Task CreateWindowAsync(CharacterRenderingOptions options, FolderContents folder = null, string text = null)
    {
        static FrameworkElement CreateView(CharacterRenderingOptions v, FolderContents f = null, string t = null)
        {
            CalligraphyView view = new(new(v, f));
            view.ViewModel.Text = String.IsNullOrWhiteSpace(t) ? "Hello" : t;
            return view;
        }

        await ViewService.Service.CreateViewAsync(() => CreateView(options, folder, text), false);
    }
}

public class CalligraphicPen : InkToolbarCustomPen
{
    public CalligraphicPen() { }

    protected override InkDrawingAttributes CreateInkDrawingAttributesCore(Brush brush, double width)
    {
        return new InkDrawingAttributes()
        {
            IgnorePressure = false,
            PenTip = PenTipShape.Circle,
            Size = new(width, 2.0f * width),
            Color = (brush as SolidColorBrush)?.Color ?? Colors.Black,
            PenTipTransform = Matrix3x2.CreateRotation((float)(Math.PI * 45d / 180d))
        };
    }
}
