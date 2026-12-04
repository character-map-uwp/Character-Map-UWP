using CharacterMap.Controls;
using CharacterMapCX.Controls;
using Microsoft.Toolkit.Uwp.UI.Controls;
using System.ComponentModel;
using Windows.System;
using Windows.UI.Core;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Core.Direct;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;

namespace CharacterMap.Views;

public class TitledDescription
{
    public string Title { get; set; }
    public string Description { get; set; }
}

public class VariantTemplateSelector : DataTemplateSelector
{
    public DataTemplate HeaderTemplate { get; set; }
    public DataTemplate VariantTemplate { get; set; }

    protected override DataTemplate SelectTemplateCore(object item)
        => item is CMFontFace ? VariantTemplate : HeaderTemplate;

    protected override DataTemplate SelectTemplateCore(object item, DependencyObject container)
        => item is CMFontFace ? VariantTemplate : HeaderTemplate;
}

[DependencyProperty("TitleLeftContent")]
[DependencyProperty("TitleRightContent")]
[DependencyProperty<FontMapViewModel>("ViewModel")]
[DependencyProperty<bool>("HideTitle")]
[DependencyProperty<FontItem>("Font")]
[DependencyProperty<GridLength>("BottomHeight")]
[AttachedProperty<CharacterRenderingOptions>("GlyphRenderingOptions")]
public sealed partial class FontMapView : ViewBase, IInAppNotificationPresenter, IPopoverPresenter, IWindowContent
{
    private BrushTransition _brushTransition = new();

    private Debouncer _sizeDebouncer { get; } = new();

    private XamlDirect _xamlDirect { get; }

    private long _previewColumnToken = long.MinValue;
    private bool _isUpdatingPreviewTypographySelector = false;
    private bool _isSyncingAxisSliders = false;

    private bool _isCompactOverlay = false;

    public bool IsStandalone { get; set; }

    // Declared here to use as x:Bind Fallback
    DWriteColorRenderOption DefaultColorRenderOption = DWriteColorRenderOption.Default;


    public FontMapView()
    {
        InitializeComponent();

        ViewModel = new FontMapViewModel(
            DesignMode ? new DialogService() : Ioc.Default.GetService<IDialogService>());

        if (DesignMode)
            return;

        RequestedTheme = ResourceHelper.GetEffectiveTheme();
        Loading += FontMapView_Loading;

        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        CharGrid.ItemSize = ViewModel.Settings.GridSize;
        CharGrid.SetDesiredContainerUpdateDuration(TimeSpan.FromSeconds(1.5));
        _xamlDirect = XamlDirect.GetDefault();
    }

    partial void OnFontChanged(FontItem o, FontItem n)
    {
        if (n is not null)
            ViewModel.SelectedFont = n;
    }

    private void FontMapView_Loading(FrameworkElement sender, object args)
    {
        PaneHideTransition.Storyboard = CreateHidePreview(false, false);
        PaneShowTransition.Storyboard = CreateShowPreview(0, false);

        if (IsStandalone)
        {
            VisualStateManager.GoToState(this, nameof(StandaloneViewState), false);

            ApplicationView.GetForCurrentView()
                .SetDesiredBoundsMode(ApplicationViewBoundsMode.UseVisible);

            Window.Current.Activate();

            LayoutRoot.KeyDown -= LayoutRoot_KeyDown;
            LayoutRoot.KeyDown += LayoutRoot_KeyDown;
        }
        else
        {
            VisualStateManager.GoToState(this, nameof(ChildViewState), false);
        }
    }

    protected override void OnLoaded(object sender, RoutedEventArgs e)
    {
        ViewModel?.Activated();
        ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        ViewModel.PropertyChanged += ViewModel_PropertyChanged;

        LayoutRoot.KeyDown -= LayoutRoot_KeyDown;
        LayoutRoot.KeyDown += LayoutRoot_KeyDown;

        if (OpenTypeOptionsSelector is not null)
            OpenTypeOptionsSelector.FeatureSet = ViewModel.TypographySet;

        UpdateCopySequenceTypography(ViewModel.ActiveTypographyCollection);
        SyncAxisSliders(VariableAxis);
        SyncAxisSliders(VariableAxisPopup);

        m_stale = true;
        m_typographyStale = true;

        Register<AppNotificationMessage>(OnNotificationMessage);
        Register<AppSettingsChangedMessage>(OnAppSettingsChanged);
        RegisterOnView<PrintRequestedMessage>(m =>
        {
            TryPrint();
        });
        RegisterOnView<ExportRequestedMessage>(m =>
        {
            TryExport();
        });
        RegisterOnView<CopyToClipboardMessage>(async m =>
        {
            if (HasThreadAccess)
                await ViewModel.RequestCopyToClipboardAsync(m);
        });

        UpdateDevUtils(false);
        UpdateDisplayMode();
        UpdateSearchStates();
        UpdateCharacterFit();
        UpdatePaneAndGridSizing();
        UpdateCopyPane();
        UpdateItemsSource();
        UpdateBrushTransition();

        PreviewColumn.Width = new GridLength(ViewModel.Settings.LastColumnWidth);
        _previewColumnToken = PreviewColumn.RegisterPropertyChangedCallback(ColumnDefinition.WidthProperty, (d, r) =>
        {
            if (PreviewColumn.Width.Value > 0)
                ViewModel.Settings.LastColumnWidth = PreviewColumn.Width.Value;
        });

        if (ViewModel.RenderingOptions is { } ops && ops.FontSize != ViewModel.Settings.GridSize / 2f)
            UpdateGridSize();

        CharGrid.EnableResizeAnimation = ViewModel.Settings.AllowExpensiveAnimations;
        CharGrid.ItemAnnotation = ViewModel.Settings.GlyphAnnotation;

        if (MapGlyphBoundsOptions is not null)
        {
            MapGlyphBoundsOptions.Changed -= OnMapGlyphBoundsOptionsChanged;
            MapGlyphBoundsOptions.Changed += OnMapGlyphBoundsOptionsChanged;
            ViewModel.UpdateRampGlyphBounds(MapGlyphBoundsOptions.IsEnabled);
        }

#if DIAGNOSTIC
        _ = CharacterMap.Diagnostics.MemoryTracker.StartAsync(ViewModel.SelectedFont?.Font?.Name ?? "start");
#endif
    }

    protected override void OnUnloaded(object sender, RoutedEventArgs e)
    {
        PreviewColumn.UnregisterPropertyChangedCallback(ColumnDefinition.WidthProperty, _previewColumnToken);
        if (MapGlyphBoundsOptions is not null)
            MapGlyphBoundsOptions.Changed -= OnMapGlyphBoundsOptionsChanged;
        ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        LayoutRoot.KeyDown -= LayoutRoot_KeyDown;

        Messenger.UnregisterAll(this);
        ViewMessenger.UnregisterAll(this);
        ViewModel?.Deactivated();

#if DIAGNOSTIC
        _ = CharacterMap.Diagnostics.MemoryTracker.StopAsync();
#endif
    }

    private void OnMapGlyphBoundsOptionsChanged(object sender, object e)
    {
        if (MapGlyphBoundsOptions is not null)
            ViewModel?.UpdateRampGlyphBounds(MapGlyphBoundsOptions.IsEnabled);
    }

    bool _cleaned = false;

    public void Cleanup()
    {
        if (_cleaned)
            return;

        _cleaned = true;

        this.Bindings.StopTracking();

        /* Release Mode in a secondary window can result in an internal XAML crash when
         * .NET GC tries to shutdown XAML objects. To avoid this we need to manually
         * remove some XAML elements from the tree ourselves.
         * 
         * This crash is typically in the internal tear-down of ListView-based controls so
         * we mostly focus on manually destroying/emptying ListViews
         *  
         *  -> Windows_UI_Xaml!DirectUI::DXamlCore::ShutdownAllPeers
            -> SharedLibrary!ICLRServices.DisconnectRCWsInCurrentApartment
              -> SharedLibrary!McgMarshal.ReleaseRCWsInCurrentApartment
                -> SharedLibrary!ComObjectCache.RemoveRCWsForContext
                  -> SharedLibrary!$8_System::__ComObject.FinalReleaseSelf
                    -> SharedLibrary!$8_System::__ComObject.Cleanup
                      -> SharedLibrary!McgMarshal.ComRelease
                        -> Windows_UI_Xaml!DirectUI::DependencyObject::OnFinalRelease
                          -> Windows_UI_Xaml!DirectUI::DependencyObject::DisconnectFrameworkPeerCore
                            -> Windows_UI_Xaml!CGrid::`scalar deleting destructor'
                              -> Windows_UI_Xaml!CFrameworkElement::~CFrameworkElement
                                -> Windows_UI_Xaml!CUIElement::~CUIElement
                                  -> Windows_UI_Xaml!CCollection::Clear
                                    -> Windows_UI_Xaml!CCollection::Destroy
                                      -> Windows_UI_Xaml!CDOCollection::Neat
                                        -> Windows_UI_Xaml!CDOCollection::ChildLeave
                                          -> Windows_UI_Xaml!CDependencyObject::SetParent
                                            -> Windows_UI_Xaml!DirectUI::DXamlCore::GetPeerPrivate
                                              -> Windows_UI_Xaml!ctl::ComObject<DirectUI::ListView>::AddRef  <-- [AV 0xC0000005]

            00007ffa`6f888770 f85f8100 ldur  x0, [x8, #-8]  ; load m_pUnkOuter (CCW) from [this - 8]
            00007ffa`6f888774 b4000120 cbz   x0, ...
            00007ffa`6f888778 f9400008 ldr   x8, [x0]       ; load CCW vtable
            00007ffa`6f88877c f9400508 ldr   x8, [x8, #8]   ; CRASH: Attempting to dereference freed CCW memory
        */

        // 0. We'll also tear down the PrintPresenter because it can cause crashes too.
        if (PrintPresenter != null)
        {
            if (PrintPresenter.Child is PopoverViewBase popover)
                popover.Hide();
            PrintPresenter.Child = null;
        }

        if (PrintCanvas != null)
            PrintCanvas.Children.Clear();

        // 1. Detach and unbind the main Character Grid
        if (CharGrid != null)
        {
            CharGrid.ContainerContentChanging -= CharGrid_ContainerContentChanging;
            CharGrid.ItemDoubleTapped -= CharGrid_ItemDoubleTapped;
            CharGrid.ItemsSource = null;
        }

        // 2. Empty the container grid so CDOCollection has 0 children during peer shutdown
        if (CharGridRoot != null)
            CharGridRoot.Children.Clear();

        // 3. Clean up GlyphRepeater if it was loaded
        if (GlyphRepeater != null)
        {
            GlyphRepeater.ContainerContentChanging -= CharGrid_ContainerContentChanging;
            GlyphRepeater.SelectionChanged -= GlyphRepeater_SelectionChanged;
            GlyphRepeater.ItemsSource = null;
        }

        if (GlyphsRoot != null)
            GlyphsRoot.Children.Clear();

        if (LigaturesRepeater != null)
        {
            LigaturesRepeater.SelectionChanged -= LigaturesRepeater_SelectionChanged;
            LigaturesRepeater.ItemsSource = null;
        }

        if (LigaturesRoot != null)
            LigaturesRoot.Children.Clear();

        if (OpenTypeRepeater != null)
            OpenTypeRepeater.ItemsSource = null;

        if (OpenTypeRoot != null)
            OpenTypeRoot.Children.Clear();

        if (OpenTypeOptionsSelector != null)
            OpenTypeOptionsSelector.FeatureSet = null;

        if (LayoutRoot != null)
            LayoutRoot.Children.Clear();

        CharacterMapCX.Controls.FontGlyphs.ReleaseGraphicsDevice(Compositor);
        CharacterMapCX.Controls.FontGlyphs.Trim();
    }

    Debouncer _gcBouncer = new(1000);
    DWriteFontFace _previousFace = null;
    DWriteFontFace _previousVariantFace = null;


    private void ViewModel_PropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(ViewModel.SelectedFont):
                UpdateStates();
                UpdateDisplayMode();
                break;
            case nameof(ViewModel.SelectedFace):
            case nameof(ViewModel.RenderingOptions):
                if (e.PropertyName == nameof(ViewModel.SelectedFace))
                {
                    _previousFace?.ReleaseFontFace();
                    _previousFace = ViewModel.SelectedFace?.Face;
                    _previousVariantFace?.ReleaseFontFace();
                    _previousVariantFace = ViewModel.SelectedFaceAnalysis?.ActiveFace;
                    _ = SetCharacterSelectionAsync();
                }
                
                _gcBouncer.Debounce(() =>
                {
                    if (_previousVariantFace != ViewModel.SelectedFaceAnalysis?.ActiveFace)
                    {
                        _previousFace?.ReleaseFontFace();
                        _previousVariantFace?.ReleaseFontFace();
                    }

                    // Clear the C++ glyph atlas cache for the old font. 
                    // The atlas slot cache holds strong ComPtr<IDWriteFontFace> references
                    // which prevents DirectWrite from dropping its massive internal bitmap caches
                    // for the font even if the user navigates away or changes a variable axis.
                    FontGlyphs.ClearAtlases(Compositor);

#if DIAGNOSTIC
                    _ = Diagnostics.MemoryTracker.SnapshotAsync(
                        "PRE-TRIM:" + (ViewModel.SelectedFont?.Font?.Name ?? "?"));
#endif

                    if (e.PropertyName == nameof(ViewModel.SelectedFace))
                    {
                        _ = Task.Run(() =>
                        {
                            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
                            GC.WaitForPendingFinalizers();
                            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);

                            CompositionDeviceManager.TrimWorkingSet();

#if DIAGNOSTIC
                        this.Enqueue(() =>
                        {
                            _ = CharacterMap.Diagnostics.MemoryTracker.SnapshotAsync(
                                "POST-TRIM:" + (ViewModel.SelectedFont?.Font?.Name ?? "?"));
                        });
#endif

                        });
                    }
                        
                });
                break;
            case nameof(ViewModel.TypographySet):
                if (OpenTypeOptionsSelector is not null)
                    OpenTypeOptionsSelector.FeatureSet = ViewModel.TypographySet;
                break;
            case nameof(ViewModel.ActiveTypographyCollection):
                UpdateCopySequenceTypography(ViewModel.ActiveTypographyCollection);
                if (ViewModel.DisplayMode != FontDisplayMode.CharacterMapState)
                    m_typographyStale = true;
                break;
            case nameof(ViewModel.SelectedTypography):
                UpdateTypography(ViewModel.SelectedTypography);
                break;
            case nameof(ViewModel.SelectedChar):
                if (ViewModel.SelectedChar is not null)
                {
                    try
                    {
                        if (PreviewGrid.Visibility == Visibility.Collapsed || PreviewGridContent.Visibility == Visibility.Collapsed)
                            return;

                        CompositionFactory.SetWithoutReposition(TxtPreview, _resizerBouncer, () =>
                        {
                            TxtPreview.ClearValue(DirectText.GlyphIndexProperty);
                            AnimationSelectionFromCharacter();
                        });
                    }
                    catch
                    {
                        // Nu Hair Don't care
                    }

                    //CompositionFactory.PlayScaleEntrance(TxtPreview, .85f, 1f);
                    //CompositionFactory.PlayEntrance(CharacterInfo.Children.ToList(), 0, 0, 40);
                }

                UpdateTypography(ViewModel.SelectedTypography);
                UpdateColrSelector();
                break;
            case nameof(ViewModel.Chars):
                UpdateItemsSource();

                if (ResourceHelper.AllowAnimation)
                    CompositionFactory.PlayEntrance(CharGrid, 166);
                break;
            case nameof(ViewModel.DisplayMode):
                UpdateDisplayMode(true);
                break;
            case nameof(ViewModel.SelectedProvider):
                UpdateDevUtils();
                break;
            case nameof(ViewModel.ShowColorGlyphs):
                var t = ColrSelector.ItemsSource;

                if (ColrSelector is { Visibility: Visibility.Visible, ItemsSource: IList<NamedTag> tags })
                {
                    if (ViewModel.ShowColorGlyphs)
                        ColrSelector.SelectedItem = ViewModel.SelectedChar.DefaultTag;
                    else
                        ColrSelector.SelectedItem = CharacterAnalysisModel.MonoRenderOption;
                }
                break;
            case nameof(ViewModel.AllowAnimation):
                UpdateBrushTransition();
                break;
        }
    }

    private void UpdateBrushTransition()
    {
        _brushTransition.Duration = ViewModel.AllowAnimation ? TimeSpan.FromSeconds(0.115) : TimeSpan.Zero;
    }

    private void OnAppSettingsChanged(AppSettingsChangedMessage msg)
    {
        RunOnUI(() =>
        {
            switch (msg.PropertyName)
            {
                case nameof(AppSettings.AllowExpensiveAnimations):
                    CharGrid.EnableResizeAnimation = ViewModel.Settings.AllowExpensiveAnimations;
                    break;
                case nameof(AppSettings.GroupCharacters):
                    UpdateItemsSource();
                    break;
                case nameof(AppSettings.GlyphAnnotation):
                    CharGrid.ItemAnnotation = ViewModel.Settings.GlyphAnnotation;
                    break;
                case nameof(AppSettings.GridSize):
                    UpdateGridSize();
                    break;
                case nameof(AppSettings.UseInstantSearch):
                    UpdateSearchStates();
                    break;
                case nameof(AppSettings.FitCharacter):
                    UpdateCharacterFit();
                    break;
                case nameof(AppSettings.EnablePreviewPane):
                    UpdatePaneAndGridSizing();
                    break;
                case nameof(AppSettings.EnableCopyPane):
                    UpdateCopyPane();
                    break;
                case nameof(AppSettings.UserRequestedTheme):
                    this.RequestedTheme = ResourceHelper.GetEffectiveTheme();
                    break;
            }
        });
    }

    private void UpdateGridSize()
    {
        ViewModel.UpdateRenderingOptions();
        UpdateDisplay();
    }

    public bool HandleInput(KeyRoutedEventArgs e)
    {
        // If ALT key is held down, ignore
        if (e.KeyStatus.IsMenuKeyDown)
        {
            // Special case for copy as PNG
            if (Utils.IsKeyDown(VirtualKey.Control) && e.Key == VirtualKey.C)
            {
                TryCopy(CopyDataType.PNG);
                return true;
            }
            return false;
        }

        if (Utils.IsKeyDown(VirtualKey.Control))
        {
            switch (e.Key)
            {
                case VirtualKey.C when Utils.IsKeyDown(VirtualKey.Shift):
                    if (ViewModel.SelectedChar.Analysis.IsFullVectorBased)
                        TryCopy(CopyDataType.SVG);
                    break;
                case VirtualKey.C:
                    TryCopy();
                    break;
                case VirtualKey.G:
                    if (MapDisplayStates.CurrentState == CharacterMapState)
                        ViewModel.Settings.GroupCharacters = !ViewModel.Settings.GroupCharacters;
                    break;
                case VirtualKey.P:
                    FlyoutHelper.PrintRequested();
                    break;
                case VirtualKey.S when ViewModel.SelectedFace is CMFontFace v:
                    ExportManager.RequestExportFontFile(v);
                    break;
                case VirtualKey.E when ViewModel.SelectedFace is CMFontFace:
                    ViewMessenger.Send(new ExportRequestedMessage());
                    break;
                case VirtualKey.Add:
                case (VirtualKey)187:
                    ViewModel.IncreaseCharacterSize();
                    break;
                case VirtualKey.Subtract:
                case (VirtualKey)189:
                    ViewModel.DecreaseCharacterSize();
                    break;
                case VirtualKey.R:
                    if (MapDisplayStates.CurrentState == CharacterMapState)
                        ViewModel.Settings.EnablePreviewPane = !ViewModel.Settings.EnablePreviewPane;
                    break;
                case VirtualKey.B:
                    if (MapDisplayStates.CurrentState == CharacterMapState)
                        ViewModel.Settings.EnableCopyPane = !ViewModel.Settings.EnableCopyPane;
                    break;
                case VirtualKey.T:
                    ViewModel.ChangeDisplayMode();
                    break;
                case VirtualKey.K:
                    _ = QuickCompareView.CreateWindowAsync(new(false));
                    break;
                case VirtualKey.Q when ViewModel.SelectedFace is CMFontFace va:
                    _ = QuickCompareView.AddAsync(ViewModel.RenderingOptions with { Axis = ViewModel.SelectedFaceAnalysis.VariationAxis.Copy() });
                    break;
                case VirtualKey.I:
                    OpenCalligraphy();
                    break;
                default:
                    return false;
            }
        }

        return true;
    }

    private void LayoutRoot_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.F11)
            Utils.ToggleFullScreenMode();
        else
            HandleInput(e);
    }

    private void UpdateItemsSource()
    {
        if (ViewModel.Chars == null)
            return;

        var item = CharGrid.SelectedItem;

        if (ViewModel.Settings.GroupCharacters)
        {
            CharGrid.ItemsSource = ViewModel.GroupedChars;
            VisualStateManager.GoToState(this, nameof(GroupListState), false);
        }
        else
        {
            CharGrid.ItemsSource = ViewModel.Chars;
            VisualStateManager.GoToState(this, FlatListState.Name, false);
        }

        this.Enqueue(() =>
        {
            if (item is not null)
                CharGrid.SelectedItem = item;
        }, CoreDispatcherPriority.Low);
    }

    private void UpdateDevUtils(bool animate = true)
    {
        // We can't bind directly to the setting as it exists 
        // across multiple dispatchers.
        RunOnUI(() =>
        {
            if (ViewModel.SelectedProvider != null)
            {
                if (animate && DevUtilsRoot.Visibility == Visibility.Collapsed && ResourceHelper.AllowAnimation)
                    CompositionFactory.PlayFullHeightSlideUpEntrance(DevUtilsRoot);

                string state = $"Dev{ViewModel.SelectedProvider.Type}State";

                if (!GoToState(state, animate))
                    GoToState(nameof(DevNoneState), animate);
            }
            else
                GoToState(nameof(DevNoneState), animate);
        });
    }

    private void UpdateDisplayMode(bool animate = false)
    {
        // TODO: Could move to a custom VisualStateManager
        if (ViewModel.DisplayMode == FontDisplayMode.CharacterMapState)
        {
            if (animate)
            {
                if (MapDisplayStates.CurrentState == TypeRampState)
                    UpdateRampToGridTransition(CharGrid, RampToGridTransition);
                else if (MapDisplayStates.CurrentState == GlyphMapState)
                    UpdateRepeaterToXTransition(GlyphRepeater, CharGrid, GlyphToGridTransition);
                else if (MapDisplayStates.CurrentState == LigatureMapState)
                    UpdateRepeaterToXTransition(LigaturesRepeater, CharGrid, LigatureToGridTransition);
                else if (MapDisplayStates.CurrentState == OpenTypeMapState)
                    UpdateRepeaterToXTransition(OpenTypeRepeater, CharGrid, OpenTypeToGridTransition);
            }
            else if (CharGrid.ItemsPanelRoot is null)
                CharGrid.Measure(CharGrid.DesiredSize);

            GoToState(CharacterMapState.Name, animate);

            this.Enqueue(() => HandleStale(CharacterMapState));
        }
        else if (ViewModel.DisplayMode == FontDisplayMode.GlyphMapState)
        {
            this.FindName(nameof(GlyphsRoot));
            if (animate)
            {
                if (MapDisplayStates.CurrentState == CharacterMapState)
                    UpdateXToXTransition(CharGrid, GlyphRepeater, GridToGlyphTransition);
                else if (MapDisplayStates.CurrentState == TypeRampState)
                    UpdateRampToGridTransition(GlyphRepeater, RampToGlyphTransition);
                else if (MapDisplayStates.CurrentState == LigatureMapState)
                    UpdateRepeaterToXTransition(LigaturesRepeater, GlyphRepeater, LigatureToGlyphTransition);
                else if (MapDisplayStates.CurrentState == OpenTypeMapState)
                    UpdateRepeaterToXTransition(OpenTypeRepeater, GlyphRepeater, OpenTypeToGlyphTransition);
            }

            GoToState(GlyphMapState.Name, animate);
        }
        else if (ViewModel.DisplayMode == FontDisplayMode.LigaturesState)
        {
            this.FindName(nameof(LigaturesRoot));
            if (animate)
            {
                if (MapDisplayStates.CurrentState == CharacterMapState)
                    UpdateXToXTransition(CharGrid, LigaturesRepeater, GridToLigaturesTransition);
                else if  (MapDisplayStates.CurrentState == GlyphMapState)
                    UpdateXToXTransition(GlyphRepeater, LigaturesRepeater, GlyphToLigaturesTransition);
                else if (MapDisplayStates.CurrentState == OpenTypeMapState)
                    UpdateRepeaterToXTransition(OpenTypeRepeater, LigaturesRepeater, OpenTypeToLigaturesTransition);
                else if (MapDisplayStates.CurrentState == TypeRampState)
                    UpdateRampToGridTransition(LigaturesRepeater, RampToLigaturesTransition);
            }

            GoToState(LigatureMapState.Name, animate);
        }
        else if (ViewModel.DisplayMode == FontDisplayMode.OpenTypeState)
        {
            this.FindName(nameof(OpenTypeRoot));
            if (animate)
            {
                if (MapDisplayStates.CurrentState == CharacterMapState)
                    UpdateXToXTransition(CharGrid, OpenTypeRepeater, GridToOpenTypeTransition);
                else if (MapDisplayStates.CurrentState == GlyphMapState)
                    UpdateXToXTransition(GlyphRepeater, OpenTypeRepeater, GlyphToOpenTypeTransition);
                else if (MapDisplayStates.CurrentState == LigatureMapState)
                    UpdateXToXTransition(LigaturesRepeater, OpenTypeRepeater, LigatureToOpenTypeTransition);
                else if (MapDisplayStates.CurrentState == TypeRampState)
                    UpdateRampToGridTransition(OpenTypeRepeater, RampToOpenTypeTransition);
            }

            GoToState(OpenTypeMapState.Name, animate);
        }
        else if (ViewModel.DisplayMode == FontDisplayMode.TypeRampState)
        {
            if (animate)
            {
                if (MapDisplayStates.CurrentState == CharacterMapState)
                    UpdateGridToRampTransition(GridToRampTransition, CharGrid);
                else if (MapDisplayStates.CurrentState == GlyphMapState)
                    UpdateGridToRampTransition(GlyphToRampTransition, GlyphRepeater);
                else if (MapDisplayStates.CurrentState == LigatureMapState)
                    UpdateGridToRampTransition(LigatureToRampTransition, LigaturesRepeater);
                else if (MapDisplayStates.CurrentState == OpenTypeMapState)
                    UpdateGridToRampTransition(OpenTypeToRampTransition, OpenTypeRepeater);
            }
            GoToState(TypeRampState.Name, animate);

            // Changes made in variation flyout on other views need to be manually updated as 
            // the axis value doesn't send propertychanged notifications to automatically
            // sync the bindings.
            SyncAxisSliders(VariableAxis);
        }
        
        // Make sure this stays in sync with programmatic changes
        ViewSelector.SelectedIndex = (int)ViewModel.DisplayMode;

        //if (animate)
        PlayFontChanged(false);

        UpdateColrSelector();
    }

    private void UpdateCharacterFit()
    {
        if (ViewModel.Settings.FitCharacter)
        {
            TxtPreview.MinHeight = ViewModel.Settings.GridSize;
            TxtPreview.MinWidth = ViewModel.Settings.GridSize;
        }
        else
        {
            TxtPreview.ClearValue(TextBlock.MinWidthProperty);
            TxtPreview.ClearValue(TextBlock.MinHeightProperty);
        }
    }

    private void UpdateSearchStates()
    {
        if (this.IsStandalone)
        {
            GoToState(
              ViewModel.Settings.UseInstantSearch ? nameof(InstantSearchState) : nameof(ManualSearchState));
        }
    }

    private void UpdateStates()
    {
        // Ideally should have been achieved with VisualState setters, buuuuut didn't work for some reason
        GoToState(ViewModel.SelectedFont == null ? NoFontState.Name : HasFontState.Name);
    }

    private void UpdatePaneAndGridSizing()
    {
        // Update VisualState transition
        if (!ViewModel.Settings.EnablePreviewPane)
            PaneHideTransition.Storyboard = CreateHidePreview(false, false);
        else
            PaneShowTransition.Storyboard = CreateShowPreview(0, false);

        GoToState(
              ViewModel.Settings.EnablePreviewPane && !_isCompactOverlay ? nameof(PreviewPaneEnabledState) : nameof(PreviewPaneDisabledState));
    }

    private void UpdateCopyPane()
    {
        string state = ViewModel.Settings.EnableCopyPane && !_isCompactOverlay ? nameof(CopySequenceEnabledState) : nameof(CopySequenceDisabledState);
        if (state == nameof(CopySequenceDisabledState))
            CopyPaneHidingTransition.Storyboard = CreateVerticalHidePane(CopySequenceRoot);
        else
            CopyPaneShowingTransition.Storyboard = CreateVerticalShowPane(CopySequenceRoot);

        GoToState(state);
    }

    private async Task UpdateCompactOverlayAsync()
    {
        var view = ApplicationView.GetForCurrentView();

        if (_isCompactOverlay)
        {
            if (view.ViewMode != ApplicationViewMode.CompactOverlay)
            {
                ViewModePreferences pref = ViewModePreferences.CreateDefault(ApplicationViewMode.CompactOverlay);
                pref.CustomSize = new Windows.Foundation.Size(420, 300);
                pref.ViewSizePreference = ViewSizePreference.Custom;
                if (await view.TryEnterViewModeAsync(ApplicationViewMode.CompactOverlay, pref))
                {
                    GoToState(nameof(CompactOverlayState));
                    SearchBox.PlaceholderText = Localization.Get("SearchBoxShorter");
                    _isCompactOverlay = true;
                }
            }
        }
        else
        {
            if (await view.TryEnterViewModeAsync(ApplicationViewMode.Default))
            {
                GoToState(nameof(NonCompactState));
                SearchBox.PlaceholderText = Localization.Get("SearchBox/PlaceholderText");
                _isCompactOverlay = false;
            }
        }

        UpdatePaneAndGridSizing();
        UpdateCopyPane();
    }

    private string UpdateStatusBarLabel(CMFontFace variant, bool keepCasing)
    {
        if (variant == null)
            return string.Empty;

        string s = Localization.Get("StatusBarCharacterCount", variant.GetCharacters().Count);

        // Hack for Zune Theme.
        if (!keepCasing)
            s = s.ToUpper();

        return s;
    }

    private string UpdateGlyphLabel(CMFontFace variant, bool keepCasing)
    {
        if (variant == null)
            return string.Empty;

        string s = Localization.Get("GlyphsCount", variant.Face.GlyphCount);

        // Hack for Zune Theme.
        if (!keepCasing)
            s = s.ToUpper();

        return s;
    }




    /* Public surface-area methods */

    public FrameworkElement GetActiveMapElement()
    {
        return ViewModel.DisplayMode switch
        {
            FontDisplayMode.LigaturesState => LigaturesRoot,
            FontDisplayMode.OpenTypeState => OpenTypeRoot,
            FontDisplayMode.GlyphMapState => GlyphsRoot,
            FontDisplayMode.TypeRampState => TypeRampRoot,
            _ => CharGrid
        };
    }

    public void OpenCalligraphy()
    {
        _ = CalligraphyView.CreateWindowAsync(
                ViewModel.RenderingOptions, ViewModel.Folder, ViewModel.Sequence);
    }

    public void SelectCharacter(Character ch)
    {
        if (ch is not null)
        {
            CharGrid.SelectedItem = ch;
            CharGrid.ScrollIntoView(ch);
        }
    }

    public void TryCopy(CopyDataType type = CopyDataType.Text)
    {
        if (FocusManager.GetFocusedElement() is TextBox or TextBlock)
            return;

        if (type != CopyDataType.Text)
        {
            ExportStyle style = ExportStyle.Black;
            Character c = ViewModel.SelectedFont?.DisplayMode == FontDisplayMode.CharacterMapState
                ? ViewModel.SelectedChar.Char
                : new GlyphCharacter((ushort)(GlyphRepeater.SelectedItem is uint i ? i : 0));

            if (ViewModel.SelectedChar.GetCharAnalysis(c, ViewModel.SelectedFaceAnalysis.ActiveFace).HasColorGlyphs
                && ViewModel.ShowColorGlyphs)
                style = ExportStyle.ColorGlyph;

            _ = ViewModel.RequestCopyToClipboardAsync(
                    new CopyToClipboardMessage(
                        DevValueType.Char,
                        c,
                        ViewModel.SelectedChar.GetCharAnalysis(c, ViewModel.SelectedFaceAnalysis.ActiveFace), ViewModel.SelectedFaceAnalysis, type)
                    { Style = style });
        }
        else
        {
            TryCopyInternal();
        }
    }

    private async void TryCopyInternal()
    {
        Character charToCopy = null;
        bool isVariantCopied = false;

        if (MapDisplayStates.CurrentState == CharacterMapState && CharGrid.SelectedItem is Character character)
        {
            charToCopy = character;

            if (PreviewTypographySelector.SelectedItem
                is TypographyVariation { IsNone: false, IsVariationMapped: true } variation)
            {
                if (ViewModel.SelectedFace?.TryGetCharacter(variation.FaceCharacterMapping, out Character mappedChar) is true)
                    charToCopy = mappedChar;
                else
                    charToCopy = Character.Get(variation.FaceCharacterMapping);

                isVariantCopied = true;
            }
        }
        else if (MapDisplayStates.CurrentState == GlyphMapState 
            && GlyphRepeater.SelectedItem is uint glyphIndex
            && ViewModel.SelectedFace is not null)
        {
            if (ViewModel.SelectedFace.TryGetCharacterForGlyph((int)glyphIndex, out Character mapped))
                charToCopy = mapped;
            else if (ViewModel.SelectedFaceAnalysis.TryGetLigature(glyphIndex, out LigatureModel ll))
                CopyLigature(ll);
        }
        else if (MapDisplayStates.CurrentState == LigatureMapState
            && LigaturesRepeater.SelectedItem is LigatureModel ligature)
        {
            CopyLigature(ligature);
        }

        if (charToCopy is null)
            return;

        if (await Utils.TryCopyToClipboardAsync(charToCopy, ViewModel))
        {
            BorderFadeInStoryboard.Begin();
            bool isVariantSelected = PreviewTypographySelector.SelectedItem is TypographyVariation { IsNone: false };
            TxtCopiedVariantMessage.SetVisible(isVariantSelected && !isVariantCopied);
        }

        /* Helper */

        async void CopyLigature(LigatureModel l)
        {
            if (await Utils.TryCopyToClipboardInternalAsync(
               l.ClipboardText,
               Utils.ToRtfEscaped(l.ClipboardText),
               ViewModel))
            {
                BorderFadeInStoryboard.Begin();
                TxtCopiedVariantMessage.SetVisible(false);
                return;
            }
        }
    }




    //------------------------------------------------------
    //
    //  UI Event Handlers
    //
    //------------------------------------------------------

    private void ToggleCompactOverlay()
    {
        _isCompactOverlay = !_isCompactOverlay;
        _ = UpdateCompactOverlayAsync();
    }

    private void BtnFit_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.Settings.FitCharacter = !ViewModel.Settings.FitCharacter;
    }

    private void OnCopyGotFocus(object sender, RoutedEventArgs e)
    {
        ((TextBox)sender).SelectAll();
    }

    private void BtnCopyCode_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: DevOption o, Tag: string s })
        {
            Utils.CopyToClipboard(s.Trim());
            BorderFadeInStoryboard.Begin();
            if (!o.SupportsTypography)
                TxtCopiedVariantMessage.SetVisible(PreviewTypographySelector.SelectedItem as TypographyFeatureInfo != TypographyFeatureInfo.None);
            else
                TxtCopiedVariantMessage.SetVisible(false);
        }
    }

    private void UserControl_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        // Make sure the PreviewColumn fits properly.
        if (e.NewSize.Width > e.PreviousSize.Width)
            return;

        _sizeDebouncer.Debounce(250, () =>
        {
            if (!this.IsLoaded)
                return;

            // Make sure PreviewColumn stays at a workable size
            if (CharGrid.Visibility == Visibility.Visible)
            {
                int size = (int)CharGrid.ActualWidth + (int)Splitter.ActualWidth + (int)PreviewGrid.ActualWidth;
                if (this.ActualWidth < size && this.ActualWidth < 700)
                {
                    PreviewColumn.Width = new GridLength(Math.Max(0, (int)(this.ActualWidth - CharGrid.ActualWidth - Splitter.ActualWidth)));
                }
            }
        });
    }

    private void OnSearchBoxGotFocus(AutoSuggestBox searchBox)
    {
        if (ViewModel.Search.Results is not null)
            searchBox.IsSuggestionListOpen = true;
        else
            ViewModel.Search.DebounceSearch(ViewModel.Search.Query, ViewModel.Settings.InstantSearchDelay);
    }

    internal void OnSearchBoxSubmittedQuery(AutoSuggestBox searchBox)
    {
        // commented below line because it will keep search result list open even when user selected an item in search result
        // searchBox.IsSuggestionListOpen = true;
        if (!string.IsNullOrWhiteSpace(ViewModel.Search.Query))
        {
            ViewModel.Search.DebounceSearch(ViewModel.Search.Query, ViewModel.Settings.InstantSearchDelay, SearchSource.ManualSubmit);
        }
        else
        {
            ViewModel.Search.Results = null;
        }
    }

    internal void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput
            && args.CheckCurrent()
            && string.IsNullOrEmpty(sender.Text)
            && !ViewModel.Settings.UseInstantSearch)
        {
            ViewModel.Search.DebounceSearch(sender.Text, 0, SearchSource.ManualSubmit);
        }
    }

    internal void SearchBox_SuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
    {
        if (args.SelectedItem is IGlyphData data)
        {
            if (ViewModel.Chars.FirstOrDefault(c => c.UnicodeIndex == data.UnicodeIndex) is Character c)
                SelectCharacter(c);
            else
                ViewModel.Notify(Localization.Get("NotificationSearchSelectedCharHidden"));
        }
    }

    internal void SearchBox_GotFocus(object sender, RoutedEventArgs e)
    {
        OnSearchBoxGotFocus(sender as AutoSuggestBox);
    }

    public void SearchBox_PreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (ViewModel.Settings.UseInstantSearch && e.Key == VirtualKey.Enter)
            e.Handled = true;
    }

    internal void SearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        OnSearchBoxSubmittedQuery(sender);
    }

    private void SearchBox_ShortcutInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (SearchBox.FocusState == FocusState.Unfocused)
            SearchBox.Focus(FocusState.Keyboard);
    }

    private void MenuFlyout_Opening(object sender, object e)
    {
        if (ViewModel.RenderingOptions is null)
        {
            // Startup has gone wrong, ViewModel has no selected character
            ViewModel.SetDefaultChar();
            MoreMenu.Hide();
        }

        if (ViewModel.SelectedFont is FontItem item)
        {
            FlyoutHelper.CreateMenu(
                MoreMenu,
                item.Font,
                ViewModel.RenderingOptions with { Axis = ViewModel.SelectedFaceAnalysis.VariationAxis.Copy(), Family = ViewModel.SelectedFont.Font },
                this.Tag as FrameworkElement,
                new()
                {
                    Standalone = IsStandalone,
                    ShowAdvanced = true,
                    IsExternalFile = ViewModel.IsExternalFile,
                    Folder = ViewModel.Folder,
                    PreviewText = ViewModel.Sequence
                });
        }
    }

    private void DevFlyout_Opening(object sender, object e)
    {
        if (sender is MenuFlyout { Items: { Count: < 2 } } menu
            && ViewModel.Providers is not null)
        {
            Style style = ResourceHelper.Get<Style>("ThemeMenuFlyoutItemStyle");
            foreach (var provider in ViewModel.Providers)
            {
                MenuFlyoutItem item = new()
                {
                    Command = ViewModel.SetDevCommand,
                    CommandParameter = provider.Type,
                    Text = provider.DisplayName,
                    Style = style
                };
                menu.Items.Add(item);
            }
        }
    }

    private void EditSuggestions_Click(object sender, RoutedEventArgs e)
    {
        Messenger.Send(new EditSuggestionsRequested());
    }

    private Visibility ShowFilePath(string filePath, bool isImported)
    {
        if (!isImported && !string.IsNullOrWhiteSpace(filePath))
            return Visibility.Visible;

        return Visibility.Collapsed;
    }

    private Task SetCharacterSelectionAsync()
    {
        return this.EnqueueAsync(() =>
        {
            if (null != CharGrid.SelectedItem)
            {
                CharGrid.ScrollIntoView(CharGrid.SelectedItem, ScrollIntoViewAlignment.Default);
            }
        }, CoreDispatcherPriority.Low);
    }

    private void SyncAxisSliders(ItemsControl control)
    {
        if (control is null)
            return;

        _isSyncingAxisSliders = true;
        try
        {
            foreach (Slider s in control.GetFirstLevelDescendantsOfType<Slider>())
            {
                if (s.DataContext is DWriteFontAxis axis && (float)s.Value != axis.Value)
                    s.Value = axis.Value;
            }
        }
        finally
        {
            _isSyncingAxisSliders = false;
        }
    }

    private void VariableAxisFlyout_Opening(object sender, object e)
    {
        if (VariableAxisPopup is null)
            return;

        IReadOnlyList<DWriteFontAxis> axes = ViewModel?.SelectedFaceAnalysis?.Analysis?.VariableAxis;
        if (!ReferenceEquals(VariableAxisPopup.ItemsSource, axes))
            VariableAxisPopup.ItemsSource = axes;

        SyncAxisSliders(VariableAxisPopup);
    }

    private void OpenTypeFlyout_Opening(object sender, object e)
    {
        ViewModel?.Activated();
        if (OpenTypeOptionsSelector is not null)
            OpenTypeOptionsSelector.FeatureSet = ViewModel?.TypographySet;
    }

    private void Slider_ValueChanged(object sender, Windows.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (_isSyncingAxisSliders)
            return;

        // ValueChanged fires BEFORE the x:Bind TwoWay setter itself (it is called by ValueChanged AFTER this handler)
        // so we need to manually push the new value to the source axis for UpdateVariations to work correctly.
        if (sender is FrameworkElement { DataContext: DWriteFontAxis axis })
            axis.Value = (float)e.NewValue;

        ViewModel.UpdateVariations();
        //CompositionFactory.SetWithoutReposition(TxtPreview, _resizerBouncer, ViewModel.UpdateVariations);
        //MarkStale();
        m_stale = true; HandleStale();
    }

    private void AxisReset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: Slider s, DataContext: DWriteFontAxis axis })
            s.Value = axis.DefaultValue;
    }

    private void CharGrid_ContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        //if (!args.InRecycleQueue && args.ItemContainer is not null)
        //{
        //    //args.ItemContainer.ContextRequested -= Grid_ContextRequested;
        //    //args.ItemContainer.ContextRequested += Grid_ContextRequested;

        //    var c = VisualTreeHelper.GetChild(args.ItemContainer, 0);
        //    var b = VisualTreeHelper.GetChild(c, 0);
        //    if (b is Border br)
        //        br.BackgroundTransition = ResourceHelper.AllowAnimation ? _brushTransition : null;
        //}
    }

    private void Grid_ContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        args.Handled = true;

        if (args.OriginalSource is FrameworkElement ef 
            && ef.GetFirstAncestorOfType<SelectorItem>() is { } f
            && f.GetDescendantsOfType<Grid>().FirstOrDefault(g => g.Tag is Character || g.Name == "Target") is Grid grid)
        {
            /* Context menu for character grid or glyph grid */
            args.Handled = true;
            Point pos = new(-10000, -10000);
            bool hasPosition = args.TryGetPosition(f, out pos);

            if (grid.Tag is Character c)
                FlyoutHelper.ShowCharacterGridContext(GridContextFlyout, grid, this, IsStandalone, hasPosition ? pos : null);
            else if (grid.Tag is uint or int)
            {
                ushort glyphIndex = Convert.ToUInt16(grid.Tag);
                GlyphCharacter gc = ViewModel.SelectedFace is not null && ViewModel.SelectedFace.TryGetCharacterForGlyph(glyphIndex, out Character mapped)
                    ? new(glyphIndex, mapped.UnicodeIndex)
                    : new(glyphIndex);

                FlyoutHelper.ShowCharacterGridContext(GridContextFlyout, grid, this, IsStandalone, hasPosition ? pos : null, gc);
            }
        }
    }

    private void SavePng_Click(object sender, RoutedEventArgs e)
    {
        /* Save from Character Grid Context Menu */
        if (sender is MenuFlyoutItem { DataContext: Character c, CommandParameter: ExportStyle style } item)
        {
            if (item.Tag is null)
            {
                _ = ViewModel.SavePngAsync(new()
                {
                    Style = style,
                    Typography = ViewModel.SelectedTypography.Feature,
                    Character = c
                });
            }
            else
            {
                _ = ViewModel.RequestCopyToClipboardAsync(
                    new CopyToClipboardMessage(
                        DevValueType.Char, c, ViewModel.SelectedChar.GetCharAnalysis(c, ViewModel.SelectedFaceAnalysis.ActiveFace), ViewModel.SelectedFaceAnalysis, CopyDataType.PNG)
                    { Style = style });
            }
        }
    }

    private void SaveSvg_Click(object sender, RoutedEventArgs e)
    {
        /* Save from Character Grid Context Menu */
        if (sender is MenuFlyoutItem { DataContext: Character c, CommandParameter: ExportStyle style } item)
        {
            if (item.Tag is null)
            {
                _ = ViewModel.SaveSvgAsync(new()
                {
                    Style = style,
                    Typography = ViewModel.SelectedTypography.Feature,
                    Character = c
                });
            }
            else
            {
                _ = ViewModel.RequestCopyToClipboardAsync(
                    new CopyToClipboardMessage(
                        DevValueType.Char, c, ViewModel.SelectedChar.GetCharAnalysis(c, ViewModel.SelectedFaceAnalysis.ActiveFace), ViewModel.SelectedFaceAnalysis, CopyDataType.SVG)
                    { Style = style });
            }
        }
    }


    private void AddClick(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { DataContext: Character c })
            AddCharToSequence(c);
    }

    private void OpenCalligraphyClick(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { DataContext: Character c })
        {
            _ = CalligraphyView.CreateWindowAsync(
                    ViewModel.RenderingOptions, ViewModel.Folder, c.Char);
        }
    }

    private void PaneButton_Loaded(object sender, RoutedEventArgs e)
    {
        ((AppBarToggleButton)sender).IsChecked = ResourceHelper.AppSettings.EnablePreviewPane;
    }

    private void ToggleCopyPaneButton_Loaded(object sender, RoutedEventArgs e)
    {
        ((AppBarToggleButton)sender).IsChecked = ResourceHelper.AppSettings.EnableCopyPane;
    }

    private void CategoryFlyout_AcceptClicked(object sender, IList<UnicodeRangeModel> e)
    {
        ViewModel.UpdateCategories(e);
    }

    private void CharGrid_ItemDoubleTapped(object sender, Character e)
    {
        AddCharToSequence(e);
    }

    private void AppBarButton_Click(object sender, RoutedEventArgs e)
    {
        AddCharToSequence(ViewModel.SelectedChar.Char);
    }

    async void AddCharToSequence(Character c)
    {
        if (CopySequenceText == null)
            return;

        CharacterAnalysisModel model = ViewModel.SelectedChar;
        if (c is not null && (model is null || model.Char != c) && ViewModel.SelectedFace is not null)
            model = new(ViewModel.SelectedFace, c, ViewModel);

        int addedLength = 0;

        if (((object)CopySequenceText) is TextBox t)
        {
            int selection = t.SelectionStart;
            addedLength = ViewModel.AddCharToSequence(
                t.SelectionStart,
                t.SelectionLength,
                model,
                c);
            t.SelectionStart = selection + addedLength;
            t.SelectionLength = 0;
        }
        else if (((object)CopySequenceText) is DirectTextBox d)
        {
            int selection = d.SelectionStart;
            addedLength = ViewModel.AddCharToSequence(
                d.SelectionStart,
                d.SelectionLength,
                model,
                c);
            d.SelectionStart = selection + addedLength;
            d.SelectionLength = 0;
        }
        else if (((object)CopySequenceText) is RichEditBox r)
        {
            int selection = r.Document.Selection.StartPosition;
            addedLength = ViewModel.AddCharToSequence(
                selection,
                r.Document.Selection.Length,
                model,
                c);
            r.Document.Selection.StartPosition = selection + addedLength;
            r.Document.Selection.EndPosition = selection + addedLength;
        }

        await Task.Delay(64);
        CopySequenceText.Focus(FocusState.Programmatic);
    }

    private void PreviewTypographySelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingPreviewTypographySelector)
            return;

        if (PreviewTypographySelector.SelectedItem is TypographyVariation tv)
        {
            CompositionFactory.SetWithoutReposition(TxtPreview, _resizerBouncer, () =>
            {
                ViewModel.SetPreviewTypographyOverride(tv);
            });
        }
        else if (PreviewTypographySelector.SelectedItem is TypographyFeatureInfo info)
        {
            Debugger.Break();
        }
    }

    private void TypeRampFlowButton_Click(object sender, RoutedEventArgs e)
    {
        TypeRampScroller.FlowDirection = TypeRampScroller.FlowDirection == FlowDirection.LeftToRight
            ? FlowDirection.RightToLeft
            : FlowDirection.LeftToRight;
    }

    private void InstallButton_Click(object sender, RoutedEventArgs e)
    {
        _ = new InstallFontDialog(ViewModel.SelectedFaceAnalysis.Analysis).ShowAsync(ContentDialogPlacement.Popup);
    }

    private void AdvancedSettings_Click(object sender, RoutedEventArgs e)
    {
        Messenger.Send<AdvancedOptionsRequested>();
    }

    private void VariableHintClick(object sender, RoutedEventArgs e)
    {
        VariationsButton.Focus(FocusState.Keyboard);
        //ViewSelector.TryFocusOn(2, FocusState.Keyboard);
    }

    private void FilterHint_Click(object sender, RoutedEventArgs e)
    {
        CharacterFilterButton.Focus(FocusState.Keyboard);
    }

    private void FindClick(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { DataContext: Character c }
            && this.IsStandalone == false
            && this.GetFirstAncestorOfType<MainPage>() is { } m)
        {
            SelectCharacter(c);
            m.CharacterSearch(c.Char);
        }
    }

    private void BtnGlyph_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: GlyphCharacter g })
            NavigateToGlyph(g.GlyphIndex);
    }

    public void NavigateToGlyph(ushort glyphIndex)
    {
        ViewModel.DisplayMode = FontDisplayMode.GlyphMapState;

        this.Enqueue(() =>
        {
            GlyphRepeater.SelectedItem = (uint)glyphIndex;
            GlyphRepeater.ScrollIntoView((uint)glyphIndex);
        }, CoreDispatcherPriority.Low);
    }

    private void ToolTip_Opened(object sender, RoutedEventArgs e)
    {
        //_ = ViewModel?.SelectedFaceAnalysis?.LoadGlyphFontAsync();
    }

    private void TxtPreview_ContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        Point? pos = null;
        //if (args.TryGetPosition(sender, out Point p))
        //    pos = p;
        PreviewOptionsButton.Flyout.ShowAt((FrameworkElement)sender, new FlyoutShowOptions() { Position = pos });
    }




    //------------------------------------------------------
    //
    //  Printing
    //
    //------------------------------------------------------

    FontMapView IPopoverPresenter.GetFontMap() => this;

    Border IPopoverPresenter.GetPresenter()
    {
        this.FindName(nameof(PrintPresenter));
        return PrintPresenter;
    }

    public GridLength GetTitleBarHeight() => TitleBar.TemplateSettings.GridHeight;

    private void TryPrint()
    {
        if (this.GetFirstAncestorOfType<MainPage>() is null)
            PrintView.Show(this);
    }

    private void TryExport()
    {
        if (this.GetFirstAncestorOfType<MainPage>() is null)
            ExportView.Show(this);
    }





    //------------------------------------------------------
    //
    //  Notifications
    //
    //------------------------------------------------------

    public InAppNotification GetNotifier()
    {
        if (NotificationRoot == null)
            this.FindName(nameof(NotificationRoot));

        return DefaultNotification;
    }

    void OnNotificationMessage(AppNotificationMessage msg)
    {
        if (this.HasThreadAccess && !this.IsStandalone)
            return;

        InAppNotificationHelper.OnMessage(this, msg);
    }




    /* Character Grid Binding Helpers */

    Character GetChar(CharacterAnalysisModel c) => c?.Char;


    // Is variable axis or typography rendering stale?
    // We don't want to bother updating CharMap if it's not the active view, 
    // so we mark the rendering as stale and handle it when it's active again.
    bool m_stale = false;
    bool m_typographyStale = false;

    Debouncer _staleDeboucner = new(16);

    void MarkStale()
    {
        m_stale = true;
        _staleDeboucner.Debounce(() =>
        {
            HandleStale();
        });
    }

    void HandleStale(VisualState state = null)
    {
        _staleDeboucner.Cancel();

        bool isCharMap = state == CharacterMapState
            || (state is null && (MapDisplayStates.CurrentState == CharacterMapState || ViewModel?.DisplayMode == FontDisplayMode.CharacterMapState));

        if (!isCharMap)
            return;

        if (m_stale)
        {
            CharGrid.ItemFontFace = ViewModel?.SelectedFaceAnalysis?.ActiveFace;
            CharGrid.UpdateFontFace();
            m_stale = false;
        }

        if (m_typographyStale)
        {
            CharGrid.ItemTypographyCollection = ViewModel?.ActiveTypographyCollection;
            CharGrid.RefreshTypographies();
            m_typographyStale = false;
        }
    }

    void ToModel(object c)
    {
        if (ViewModel.SelectedChar?.Char == c as Character)
            return;

        // 1. Persist render option
        NamedTag opt = ViewModel.ShowColorGlyphs ? CharacterAnalysisModel.DefaultRenderOption : CharacterAnalysisModel.MonoRenderOption;
        if (ViewModel.SelectedChar is { HasColorRenderOptions: true } existing
            && ColrSelector.SelectedItem is NamedTag tag)
            opt = tag;

        if (ViewModel.SelectedFace is not null && c is not null)
        {
            ViewModel.SelectedChar = new(ViewModel.SelectedFace, c as Character, ViewModel, opt);
            UpdateColrSelector();
        }
    }

    private void UpdateColrSelector()
    {
        if (ViewModel?.SelectedFace is null)
        {
            ColrSelector.Visibility = Visibility.Collapsed;
            return;
        }

        NamedTag currentTag = ColrSelector.SelectedItem as NamedTag;

        switch (ViewModel.DisplayMode)
        {
            case FontDisplayMode.CharacterMapState:
                ColrSelector.SelectedItemsSource = ViewModel.SelectedChar?.ColrRenderItems;
                ColrSelector.Visibility = ViewModel.SelectedChar is { HasColorRenderOptions: true }
                    ? Visibility.Visible
                    : Visibility.Collapsed;
                break;

            case FontDisplayMode.GlyphMapState:
                    UpdateForIndex(GlyphRepeater?.SelectedItem as uint?);
                break;

            case FontDisplayMode.LigaturesState:
                    UpdateForIndex((LigaturesRepeater?.SelectedItem as LigatureModel)?.LigatureGlyph);
                break;

            default:
                ColrSelector.Visibility = Visibility.Collapsed;
                break;
        }

        void UpdateForIndex(uint? idx)
        {
            if (idx.HasValue)
            {
                DWriteTextLayoutAnalysis analysis = Utils.GetInterop().AnalyzeGlyphLayout(ViewModel.SelectedFace.Face, (ushort)idx.Value);
                (bool hasOptions, ItemsSelectionModel items) = CharacterAnalysisModel.CreateColorOptions(analysis, ViewModel.ShowColorGlyphs, currentTag);
                ColrSelector.SelectedItemsSource = items;
                ColrSelector.SetVisible(hasOptions);
            }
            else
            {
                ColrSelector.SetVisible(false);
            }
        }
    }

    private void UpdateDisplay()
    {
        TxtPreview.FontSize = Core.Converters.GetFontSize(ViewModel.Settings.GridSize);
        if (ViewModel.Settings.FitCharacter)
        {
            TxtPreview.MinHeight = ViewModel.Settings.GridSize;
            TxtPreview.MinWidth = ViewModel.Settings.GridSize;
        }

        RunOnUI(async () =>
        {
            if (!this.IsLoaded)
                return;

            if (ViewModel.Settings.AllowExpensiveAnimations)
            {
                CharGrid.UpdateSize(ViewModel.Settings.GridSize);
            }
            else
            {
                // We apply the size changes by clearing the ItemsSource and resetting it,
                // allowing the GridView to re-layout all of it's items with their new size.
                CharGrid.ItemsSource = null;
                CharGrid.ItemSize = ViewModel.Settings.GridSize;
                await Task.Yield();
                CharGrid.ItemsSource = ViewModel.GroupedChars;
                ViewModel.SetDefaultChar();
                _ = SetCharacterSelectionAsync();
            }
        });
    }

    void UpdateCopySequenceTypography(DWriteTypographyCollection col)
    {
        if (CopySequenceText is not null)
            CopySequenceText.Typography = col;
    }

    void UpdateTypography(TypographyVariation info, bool previewOnly = false)
    {
        if (ViewModel.IsLoadingCharacters || ViewModel.Chars == null)
            return;

        if (CopySequenceText != null && !previewOnly)
            UpdateCopySequenceTypography(ViewModel.ActiveTypographyCollection);
    }

    Visibility GetAlternatesVis(TypographyVariation global, List<TypographyVariation> info)
    {
        Visibility vis = info == null || info.Count <= 1 ? Visibility.Collapsed : Visibility.Visible;

        void Update()
        {
            if (ViewModel.SelectedChar?.Variations is { } vars)
            {
                _isUpdatingPreviewTypographySelector = true;
                try
                {
                    // The character might not support the current ViewModel typography, so make sure we fallback
                    // to an appropriate selection without triggering a manual override
                    if (vars.FirstOrDefault(v => v.Feature == global.Feature) is { } match)
                        PreviewTypographySelector.SelectedItem = match;
                    else
                        PreviewTypographySelector.SelectedItem = vars.FirstOrDefault();
                }
                finally
                {
                    _isUpdatingPreviewTypographySelector = false;
                }
            }
        }

        Update();

        // Hack to ensure properly set when switching between characters in a font
        this.Enqueue(Update);

        return vis;
    }





    //------------------------------------------------------
    //
    //  Glyph Map
    //
    //------------------------------------------------------

    private int ToInt(FontDisplayMode mode) => (int)mode;

    Debouncer _resizerBouncer = new(250);

    private void GlyphRepeater_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GlyphRepeater.SelectedItem is uint i)
        {
            CompositionFactory.SetWithoutReposition(TxtPreview, _resizerBouncer, () =>
            {
                TxtPreview.GlyphIndex = (int)i;
                AnimateSelectionFromGlyph();
            });
            UpdateColrSelector();
        }
    }

    private void GlyphGrid_ContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        if (!args.InRecycleQueue && args.ItemContainer is not null)
        {
            CharGrid_ContainerContentChanging(sender, args);

            // x:Bind & Binding were causing memory issues. Handle it manually for now.
            if (args.ItemContainer.ContentTemplateRoot is Grid g && args.Item is UInt32 item)
            {
                
                SetGlyphContainer(
                    ViewModel, 
                    args.ItemContainer, 
                    item, 
                    ViewModel.RenderingOptions);
            }
        }
    }

    static void SetGlyphContainer(FontMapViewModel viewModel, SelectorItem s, UInt32 item, CharacterRenderingOptions options)
    {
        s.Height = viewModel.Settings.GridSize;
        s.Width = viewModel.Settings.GridSize;

        Grid g = (Grid)s.ContentTemplateRoot;
        g.Tag = item;

        if (g.Children[0] is FontGlyphs f)
        {
            f.BlockUpdates = true;
            f.FontFace = options.ActiveFontFace;
            f.FontSize = viewModel.Settings.GridSize /2f;
            f.IsColorFontEnabled = options.IsColorRenderingEnabled;
            f.StyleSimulations = options.ActiveFontFace.Properties.Simulations;
            f.Indices = item.ToString();
            f.Update();
        }

        if (g.Children[1] is TextBlock t)
            t.Text = item.ToString();
    }

    Debouncer _glyphDebouncer = new (200);

    static partial void OnGlyphRenderingOptionsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ExtendedGridView gv
            && e.NewValue is CharacterRenderingOptions o
            && gv.Tag is FontMapView view)
        {
            view._glyphDebouncer.Debounce(() =>
            {
                if (gv.GetActiveContainers<ExtendedGridViewItem>() is { } containers)
                {
                    foreach (var c in containers)
                        if (c.ContentTemplateRoot is Grid g && c.Content is UInt32 item)
                            SetGlyphContainer(view.ViewModel, c, item, o);
                }
            });
        }
    }





    //------------------------------------------------------
    //
    //  Ligatures Map
    //
    //------------------------------------------------------

    private void LigaturesRepeater_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LigaturesRepeater?.SelectedItem is LigatureModel model)
        {
            CompositionFactory.SetWithoutReposition(TxtPreview, _resizerBouncer, () =>
            {
                TxtPreview.GlyphIndex = (int)model.LigatureGlyph;
                AnimateSelectionFromGlyph(LigaturesRepeater);
            });
            UpdateColrSelector();
        }
    }

    private void LigatureCard_ContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        FlyoutHelper.ShowLigatureFlyout(sender, args, this);
    }

    private void ToolTipFontGlyphsLoading(FrameworkElement sender, object args)
    {
        // ElementName binding to ListView doesn't work in ToolTip, so manually set the properties
        if (sender is FontGlyphs g)
        {
            g.FontFace = ViewModel.SelectedFaceAnalysis?.Face.Face;
            g.StyleSimulations = ViewModel.SelectedFaceAnalysis?.StyleSimulation ?? StyleSimulations.None;
            g.IsColorFontEnabled = ViewModel.ShowColorGlyphs;
        }
    }





    //------------------------------------------------------
    //
    //  OpenType Map
    //
    //------------------------------------------------------

    private void OpenTypeRepeater_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (OpenTypeRepeater?.SelectedItem is OpenTypeSubstitutionModel model)
        {
            CompositionFactory.SetWithoutReposition(TxtPreview, _resizerBouncer, () =>
            {
                TxtPreview.GlyphIndex = (int)model.Substitute.GlyphIndex;
                AnimateSelectionFromGlyph(OpenTypeRepeater);
            });
            UpdateColrSelector();
        }
    }
}




//------------------------------------------------------
//
//  Window Handling
//
//------------------------------------------------------

public partial class FontMapView
{
    public static Task CreateNewViewForFontAsync(CMFontFamily font, StorageFile sourceFile = null, CharacterRenderingOptions options = null)
    {
        FrameworkElement CreateView()
        {
            FontItem item = new FontItem(font);
            item.Selected = options?.Face ?? font.DefaultFace;

            FontMapView map = new()
            {
                IsStandalone = true,
                ViewModel = { SelectedFont = item, IsExternalFile = sourceFile != null, SourceFile = sourceFile }
            };

            // Attempt to apply any custom rendering options from the source view
            if (options != null && options.Face != null && font.RealFaces.Contains(options.Face))
            {
                if (options.Typography is { Count: > 0 })
                    map.ViewModel.TypographySet?.ApplyFrom(options.Typography);
            }

            return map;
        }

        return ViewService.Service.CreateViewAsync(CreateView, false);
    }
}
