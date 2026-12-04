using CharacterMap.Controls;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Toolkit.Uwp.UI.Controls;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using System.ComponentModel;
using System.Windows.Input;
using Windows.ApplicationModel.Core;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;
using Windows.UI.Core;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Markup;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Animation;

namespace CharacterMap.Views;

[DependencyProperty<bool>("IsEnabled", true)]
[DependencyProperty<bool>("IsPaneOpen", true)]
[DependencyProperty<double>("Opacity", 1d)]
[DependencyProperty<Thickness>("Margin", "new Thickness()")]
[DependencyProperty<Thickness>("FontsTabContainerMargin", "new Thickness()")]
[DependencyProperty<Visibility>("Visibility", Visibility.Visible)]
[DependencyProperty<Visibility>("OpenFontPaneButtonVisibility", Visibility.Collapsed)]
[DependencyProperty<Visibility>("TitleHidePaneVisibility", Visibility.Visible)]
[DependencyProperty<Visibility>("TitleShowPaneVisibility", Visibility.Collapsed)]
[DependencyProperty<Visibility>("SubMenuButtonVisibility", Visibility.Collapsed)]
[DependencyProperty<Visibility>("OverlayPaneRootBackgroundVisibility", Visibility.Collapsed)]
[DependencyProperty<Brush>("OverlayPaneRootBackground")]
[DependencyProperty<SplitViewDisplayMode>("DisplayMode", SplitViewDisplayMode.Inline)]
[DependencyProperty<GridLength>("CollapsedTabColumnWidth", "new GridLength(0)")]
[DependencyProperty<DataTemplate>("FontListToolTipTemplate")]

public partial class SplitViewSettings : DependencyObject
{
    /* 
     * Main SplitView can be removed from the VisualTree, breaking any 
     * VisualStates that directly target it. Instead we target this shim
     * and SplitView binds to it.
     */
}

[DependencyProperty<double>("FontListFontSize", 12d)]
public sealed partial class MainPage : ViewBase, IInAppNotificationPresenter, IPopoverPresenter
{
    public static DispatcherQueue MainDispatcher { get; private set; }

    public MainViewModel ViewModel { get; }

    private Debouncer _fontListDebouncer { get; } = new ();

    private UISettings _uiSettings { get; }

    private ICommand FilterCommand { get; }

    private ICommand CollectionSelectedCommand { get; }

    private object _blockRefreshScroll = null;

    bool _disableMapChange = true;


    public MainPage() : this(null) { }

    public MainPage(MainViewModelArgs args)
    {
        InitializeComponent();

        // If ViewModel is null, then this is the "primary" application Window
        if (args is null)
        {
            ViewModel = Ioc.Default.GetService<MainViewModel>();
            MainDispatcher = this.GetDispatcherQueue();
            Register<EditSuggestionsRequested>(m => ShowEditSuggestions());
            Register<AdvancedOptionsRequested>(m => ShowAdvancedOptions());
        }
        else
        {
            ViewModel = new MainViewModel(args);
        }

        if (DesignMode)
            return;

        // This is requires to fix a bug where characters don't show up
        // until the grid is resized on themes that don't support tabs.
        // Not sure *why*, but this works as a fix for now.
        if (ResourceHelper.SupportsTabs is false)
            FontMap.Visibility = Visibility.Collapsed;

        ViewModel.PropertyChanged += ViewModel_PropertyChanged;

        Register<CollectionsUpdatedMessage>(OnCollectionsUpdated);
        Register<AppSettingsChangedMessage>(OnAppSettingsChanged);
        RegisterOnView<ModalClosedMessage>(m =>
        {
            OnModalClosed();
        });
        RegisterOnView<PrintRequestedMessage>(m =>
        {
            PrintView.Show(this);

            // NB: Printing works by using an off-screen canvas inside
            //     the FontMapView. OnModelOpened hides this canvas
            //     preventing printing from working. So in the case of 
            //     printing, we do *not* hide the FontMap
            OnModalOpened(false);
        });
        RegisterOnView<ExportRequestedMessage>(m =>
        {
            ExportView.Show(this);
            OnModalOpened();
        });

        this.SizeChanged += MainPage_SizeChanged;
        _uiSettings = new UISettings();

        if (ViewModel.IsSecondaryView is false)
        {
            _uiSettings.ColorValuesChanged += OnColorValuesChanged;
            _uiSettings.AnimationsEnabledChanged += OnAnimationsEnabledChanged;
        };

        FilterCommand = new RelayCommand<object>(e => OnFilterClick(e));
        CollectionSelectedCommand = new RelayCommand<object>(e =>
        {
            if (!FontsSemanticZoom.IsZoomedInViewActive)
                FontsSemanticZoom.IsZoomedInViewActive = true;

            ViewModel.SelectedCollection = e as IFontCollection;
        });
    }

    void ViewModel_PropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(ViewModel.GroupedFontList):
                if (ViewModel.IsLoadingFonts)
                    return;

                if (ViewModel.AllowAnimation && !ViewModel.IsSearchResults)
                {
                    CompositionFactory.PlayEntrance(LstFontFamily, 66, 100);
                    CompositionFactory.PlayEntrance(GroupLabel, 0, 0, 80);
                    if (InlineLabelCount.Visibility == Visibility.Visible)
                        CompositionFactory.PlayEntrance(InlineLabelCount, 83, 0, 80);
                }
                break;

            case nameof(ViewModel.SelectedFont):
                if (ViewModel.SelectedFont != null)
                {
                    SetSelectedItem(ViewModel.SelectedFont);
                    if (ViewModel.TabIndex > -1 && !ViewModel.IsCreating)
                    {
                        ViewModel.Fonts[ViewModel.TabIndex].SetFont(ViewModel.SelectedFont);
                        FontMap.Font = ViewModel.Fonts[ViewModel.TabIndex];

                        if (_disableMapChange)
                            _disableMapChange = false;
                        else
                            FontMap.PlayFontChanged();
                    }
                }
                break;

            case nameof(ViewModel.TabIndex):
                if (ViewModel.TabIndex > -1)
                {
                    if (ViewModel.Fonts[ViewModel.TabIndex].Font is CMFontFamily font
                        && LstFontFamily.SelectedItem as CMFontFamily != font)
                    {
                        _disableMapChange = true;
                        SetSelectedItem(font);
                        StartScrollSelectedIntoView(); // Scrolls font into view
                    }
                }
                break;

            case nameof(ViewModel.FontSearch):
            case nameof(ViewModel.IsSearchResults):
                // Required to prevent crash with SemanticZoom when there
                // are no items in the results list
                if (!FontsSemanticZoom.IsZoomedInViewActive)
                    FontsSemanticZoom.IsZoomedInViewActive = true;
                break;

            case nameof(ViewModel.IsLoadingFonts):
            case nameof(ViewModel.IsLoadingFontsFailed):
                UpdateLoadingStates();
                break;

            case nameof(ViewModel.AllowAnimation):
                UpdateAnimation();
                break;
        }
    }

    void OnAppSettingsChanged(AppSettingsChangedMessage msg)
    {
        switch (msg.PropertyName)
        {
            case nameof(AppSettings.UseFontForPreview):
                OnFontPreviewUpdated();
                break;

            case nameof(AppSettings.FontListFontSizeIndex):
                RunOnUI(() => FontListFontSize = ResourceHelper.GetFontListFontSize());
                break;

            case nameof(AppSettings.UseMenuNavigationBar):
                RunOnUI(() => UpdateMenuBar());
                break;
        }
    }

    protected override void OnLoaded(object sender, RoutedEventArgs e)
    {
        Register<ImportMessage>(OnFontImportRequest);
        Register<AppNotificationMessage>(OnNotificationMessage);

        ViewModel.FontListCreated -= ViewModel_FontListCreated;
        ViewModel.FontListCreated += ViewModel_FontListCreated;

        UpdateLoadingStates();

        FontMap.ViewModel.Folder = ViewModel.Folder;

        UpdateMenuSize();
    }

    protected override void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (ViewModel.IsSecondaryView)
        {
            // For Secondary Views, cleanup EVERYTHING to allow the view to get
            // dropped from memory
            _uiSettings.ColorValuesChanged -= OnColorValuesChanged;
            _uiSettings.AnimationsEnabledChanged -= OnAnimationsEnabledChanged;
            Messenger.UnregisterAll(this);
            this.Bindings.StopTracking();
            ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
            this.FontMap.Cleanup();

            //foreach (var font in this.ViewModel.FontList)
            //    foreach (var face in font.Variants)
            //        face.Trim();
        }
        else
        {
            // Primary/Main view might actually be restored at some point, so
            // don't unhook *everything*
            Unregister<ImportMessage>();
            Unregister<AppNotificationMessage>();
        }

        ViewModel.FontListCreated -= ViewModel_FontListCreated;
    }

    void MainPage_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.NewSize.Width == 0)
            return;

        if (e.NewSize.Width < 900)
            GoToState(nameof(CompactViewState));
        else if (ViewStates.CurrentState == CompactViewState)
            GoToState(nameof(DefaultViewState));

        if (ApplicationView.GetForCurrentView().IsFullScreenMode)
            GoToState(nameof(FullscreenState));
        else
            GoToState(nameof(WindowState));

        UpdateMenuSize();
    }

    void OnColorValuesChanged(UISettings settings, object e)
    {
        RunOnUI(() =>
        {
            Messenger.Send(new AppSettingsChangedMessage(nameof(AppSettings.UserRequestedTheme)));
            ResourceHelper.AppSettings.UpdateTheme();
        });
    }

    void OnAnimationsEnabledChanged(UISettings sender, UISettingsAnimationsEnabledChangedEventArgs args)
    {
        RunOnUI(() =>
        {
            Messenger.Send(new AppSettingsChangedMessage(nameof(AppSettings.UseSelectionAnimations)));
            Messenger.Send(new AppSettingsChangedMessage(nameof(AppSettings.AllowExpensiveAnimations)));
            Messenger.Send(new AppSettingsChangedMessage(nameof(AppSettings.UseFluentPointerOverAnimations1)));
        });
    }

    public async void UpdateLoadingStates()
    {
        TitleBar.TryUpdateMetrics();

        if (ViewModel.IsLoadingFonts && !ViewModel.IsLoadingFontsFailed)
            GoToState(nameof(FontsLoadingState));
        else if (ViewModel.IsLoadingFontsFailed)
            GoToState(nameof(FontsFailedState));
        else
        {
            UpdateMenuBar(false);
            GoToState(nameof(FontsLoadedState), false);
            FontListFontSize = ResourceHelper.GetFontListFontSize();
            if (ResourceHelper.AllowAnimation)
            {
                List<UIElement> content = [
                    FontListSearchBox,
                    FontsSemanticZoom,
                    FontMap.CharGridHeader
                ];

                if (FontMap.ViewModel.DisplayMode == FontDisplayMode.CharacterMapState)
                {
                    content.Add(FontMap.SplitterContainer);
                    content.Add(FontMap.CharGrid);
                }
                else if (FontMap.ViewModel.DisplayMode != FontDisplayMode.TypeRampState)
                    content.Add(FontMap.PreviewGrid);

                if (FontMap.ViewModel.DisplayMode != FontDisplayMode.CharacterMapState
                    && FontMap.GetActiveMapElement() is FrameworkElement active)
                    content.Add(active);

                CompositionFactory.PlayStartUpAnimation(
                    [
                        OpenFontPaneButton,
                        FontListFilter,
                        TitleButtonsPanel,
                        FontMap.FontTitleBlock,
                        FontMap.SearchBox,
                        BtnSettings
                    ],
                    content);

                UpdateMenuSize();
            }

            // Allow initial layout, animations, and first frame to settle
            // then run some post-launch memory cleanup
            await Task.Delay(3000);
            this.Enqueue(() =>
            {
                // 1. Reclaim managed startup garbage
                GC.Collect(2, GCCollectionMode.Forced, true, true);
                GC.WaitForPendingFinalizers();
                GC.Collect(2, GCCollectionMode.Forced, true, true);
                // 2. Trim DirectX driver buffers and working set
                CharacterMapCX.CompositionDeviceManager.Trim();
            }, CoreDispatcherPriority.Low);
        }
    }

    void ViewModel_FontListCreated(object sender, EventArgs e)
    {
        StartScrollSelectedIntoView();
    }

    void StartScrollSelectedIntoView()
    {
        object target = _blockRefreshScroll;
        _blockRefreshScroll = null;

        this.Enqueue(async () =>
        {
            await Task.Delay(50);
            if (target is null)
                target = LstFontFamily.SelectedItem;

            if (target is not null)
            {
                LstFontFamily.ScrollIntoView(
                    target, ScrollIntoViewAlignment.Leading);
            }
        }, CoreDispatcherPriority.Low);
    }

    void TogglePane_Click(object sender, RoutedEventArgs e)
    {
        if (SplitView.DisplayMode == SplitViewDisplayMode.Inline)
            GoToState(nameof(CollapsedViewState));
        else
            GoToState(nameof(DefaultViewState));
    }

    void SetSelectedItem(CMFontFamily font)
    {
        LstFontFamily.SelectedItem = font;
        // Required for tabs with fonts not in FontList
        if (LstFontFamily.SelectedItem as CMFontFamily != font)
            LstFontFamily.SelectedItem = null;
    }

    void FontMapContainer_AddTabButtonClick(TabView sender, object args)
    {
        ViewModel.Fonts.Add(new(ViewModel.SelectedFont));
        FontsTabBar.SelectedIndex = ViewModel.Fonts.Count - 1;
    }

    void FontMapContainer_TabCloseRequested(TabView sender, TabViewTabCloseRequestedEventArgs args)
    {
        ViewModel.TryCloseTab(sender.TabItems.IndexOf(args.Item));
    }

    void TabViewItem_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if (sender is FrameworkElement f && f.DataContext is FontItem item)
            ViewModel.TryCloseTab(FontsTabBar.TabItems.IndexOf(item));
    }

    void BtnSettings_OnClick(object sender, RoutedEventArgs e) => ShowSettings();

    void ShowAbout() => ShowSettings(10);

    public void ShowSettings(int idx = 0)
    {
        if (idx == 0)
            NavPresenter.Target = nameof(SettingsView);
        else
            NavPresenter.Target = $"{nameof(SettingsView)}{idx}";
    }

    public void ShowSettingsInternal(int idx = 0)
    {
        // Zune theme shows settings button early right now, so to avoid
        // crashing do nothing until fonts are loaded
        if (ViewModel.IsLoadingFonts)
            return;

        DismissMenu();

        this.FindName(nameof(SettingsView));
        SettingsView.Show(
            FontMap.ViewModel.RenderingOptions, 
            ViewModel.SelectedFont, idx);
        OnModalOpened();
    }

    private void FontsTabBar_TabDroppedOutside(TabView sender, TabViewTabDroppedOutsideEventArgs args)
    {
        if (args.Item is FontItem font)
            _ = FontMapView.CreateNewViewForFontAsync(font.Font);
    }

    async void OnModalOpened(bool hideFontMap = true)
    {
        // Hide FontMap when a modal is showing to improve the performance
        // of resizing the window (by skipping having to rearrange the character
        // map when it is not actually "visible" on screen.

        // We delay disabling rendering as animations for showing the modal
        // may still be playing
        if (hideFontMap)
        {
            await Task.Delay(200);
            if (AreModalsOpen())
                FontMap.Visibility = Visibility.Collapsed;
        }

        UpdateModalStates(AreModalsOpen());
    }

    void OnModalClosed()
    {
        if (AreModalsOpen())
        {
            FontMap.Visibility = Visibility.Collapsed;
            UpdateModalStates(true);
        }
        else
        {
            FontMap.Visibility = Visibility.Visible;
            UpdateModalStates(false);
        }
    }

    void UpdateModalStates(bool open)
    {
        string state = open ? nameof(ModalOpenState) : nameof(NoModalOpenState);
        GoToState(state);
    }

    bool AreModalsOpen()
    {
        return (SettingsView != null && SettingsView.IsOpen)
                 || (PrintPresenter != null && PrintPresenter.Child != null);
    }

    void LayoutRoot_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.F11)
            Utils.ToggleFullScreenMode();
        else if (Utils.IsKeyDown(VirtualKey.Control))
        {
            // Check to see if any basic modals are open first
            if (AreModalsOpen())
                return;

            if (!FontMap.HandleInput(e))
            {
                // If ALT key is held down, ignore
                if (e.KeyStatus.IsMenuKeyDown)
                    return;

                switch (e.Key)
                {
                    case VirtualKey.N:
                        if (ViewModel.SelectedFont is CMFontFamily fnt)
                            _ = FontMapView.CreateNewViewForFontAsync(fnt);
                        break;
                    case VirtualKey.Delete:
                        if (ViewModel.SelectedFont is CMFontFamily font && font.HasImportedFiles)
                            FlyoutHelper.RequestDelete(font);
                        break;
                    case VirtualKey.L:
                        TogglePane_Click(null, null);
                        break;
                }
            }
        }
    }

    void FontsTabBar_Loaded(object sender, RoutedEventArgs e)
    {
        // 1. Ensure animations are correct
        UpdateAnimation();

        // 2. Create the popup Menu
        if (sender is FrameworkElement f
            && f.GetDescendantsOfType<Button>().FirstOrDefault(b => b.Name == "CollectionButton") is Button b
            && b.Flyout is MenuFlyout menu
            && menu.Items.FirstOrDefault() is MenuFlyoutItem item)
        {
            item.Click -= Item_Click;
            item.Click += Item_Click;

            menu.Opening -= Menu_Opening;
            menu.Opening += Menu_Opening;
        }



        /* Helper Methods */

        List<CMFontFamily> GetActiveFonts() => ViewModel.Fonts.Where(f => !f.IsCompact).Select(f => f.Font).Distinct().ToList();
        List<CMFontFace> GetActiveVariants() => ViewModel.Fonts.Where(f => !f.IsCompact).Select(f => f.Selected).Distinct().ToList();

        void Menu_Opening(object sender, object e)
        {
            // Build Menu
            if (sender is MenuFlyout menu)
            {
                if (ViewModel.Fonts.All(f => f.IsCompact))
                {
                    // If all tabs are collapsed there are no active fonts so these 
                    // buttons no nothing
                    foreach (var item in menu.Items)
                        item.IsEnabled = false;
                }
                else
                {
                    foreach (var item in menu.Items)
                        item.IsEnabled = true;

                    if (menu.Items.OfType<MenuFlyoutSubItem>().FirstOrDefault() is MenuFlyoutSubItem c)
                    {
                        // Rebuild the collections menu
                        menu.Items.Remove(c);
                        FlyoutHelper.AddCollectionItems(menu, null, GetActiveFonts(), "AddActiveToCollectionItem/Text");
                    }
                }
            }
        }

        void Item_Click(object sender, RoutedEventArgs e)
        {
            ShowCompare(GetActiveVariants());
        }
    }

    void LstFontFamily_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ViewModel.IsLoadingFonts is false &&
            e.AddedItems.FirstOrDefault() is CMFontFamily font)
        {
            ViewModel.SelectedFont = font;
        }
    }

    void OpenFontPaneButton_Click(object sender, RoutedEventArgs e)
    {
        SplitView.IsPaneOpen = !SplitView.IsPaneOpen;
    }

    void OnCollectionsUpdated(CollectionsUpdatedMessage msg)
    {
        if (ViewModel.InitialLoad.IsCompleted)
        {
            if (HasThreadAccess)
                ViewModel.RefreshFontList(ViewModel.SelectedCollection);
            else
                RunOnUI(() => ViewModel.RefreshFontList(ViewModel.SelectedCollection));
        }
    }

    string UpdateFontCountLabel(List<CMFontFamily> fontList, bool keepCasing)
    {
        if (fontList != null)
        {
            string s = (string)ResourceHelper.Get<IValueConverter>("TitleConverter").Convert(
                Localization.Get("StatusBarFontCount", fontList.Count), typeof(string), null, null);

            // Hack for Zune Theme.
            if (!keepCasing)
                s = s.ToUpper();

            return s;
        }

        return string.Empty;
    }

    void OnFilterClick(object parameter)
    {
        if (parameter is BasicFontFilter filter)
        {
            if (!FontsSemanticZoom.IsZoomedInViewActive)
                FontsSemanticZoom.IsZoomedInViewActive = true;

            if (filter == ViewModel.FontListFilter)
                ViewModel.RefreshFontList();
            else
                ViewModel.FontListFilter = filter;
        }
    }

    void OnFontPreviewUpdated()
    {
        if (ViewModel.InitialLoad.IsCompleted)
        {
            _fontListDebouncer.Debounce(16, () =>
            {
                RunOnUI(() =>
                {
                    // Need the fonts to update the fonts used to show the names
                    // in the font list which are only evaluated on creating the 
                    // ItemTemplate, so make a new list;
                    ViewModel.RefreshFontList(ViewModel.SelectedCollection);

                    // Update tabs font previews
                    ViewModel.NotifyTabs();
                });
            });
        }
    }

    void OnFontSizeUpdated()
    {
        if (ViewModel.InitialLoad.IsCompleted)
        {
            RunOnUI(() =>
            {
                FontListFontSize = ResourceHelper.GetFontListFontSize();
            });
        }
    }

    void LstFontFamily_ContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        args.ItemContainer.PointerPressed -= ItemContainer_PointerPressed;
        args.ItemContainer.PointerPressed += ItemContainer_PointerPressed;

        args.ItemContainer.ContextRequested -= ItemContainer_ContextRequested;
        args.ItemContainer.ContextRequested += ItemContainer_ContextRequested;
    }

    void ItemContainer_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        /* MIDDLE CLICK FOR FONT LIST */
        var pointer = e.GetCurrentPoint(sender as FrameworkElement);
        if (pointer.Properties.IsMiddleButtonPressed
            && sender is ListViewItem f
            && f.Content is CMFontFamily font)
        {
            if (ViewModel.Settings.DisableTabs
                || ResourceHelper.SupportsTabs is false
                || ViewService.Current.GetKeyState(VirtualKey.Control).HasFlag(CoreVirtualKeyStates.Down))
                _ = FontMapView.CreateNewViewForFontAsync(font);
            else
            {
                ViewModel.Fonts.Insert(ViewModel.TabIndex + 1, new(font));

                if (ViewService.Current.GetKeyState(VirtualKey.Shift).HasFlag(CoreVirtualKeyStates.Down))
                    ViewModel.TabIndex += 1;
            }
        }
    }

    void ItemContainer_ContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        /* RIGHT CLICK MENU FOR FONT LIST */
        if (sender is ListViewItem f && f.Content is CMFontFamily font)
        {
            args.Handled = true;
            FlyoutBase.SetAttachedFlyout(f, FontListFlyout);
            FlyoutHelper.CreateMenu(
                    FontListFlyout,
                    font,
                    CharacterRenderingOptions.CreateDefault(font),
                    null,
                    new()
                    {
                        Folder = ViewModel.Folder,
                        PreviewText = FontMap.ViewModel.Sequence,
                        AddToCollectionCommand = () => { _blockRefreshScroll = font; }
                    });

            args.TryGetPosition(sender, out Point pos);
            FontListFlyout.ShowAt(sender, pos);
        }
    }

    void TabViewItemContext_Opening(object sender, object e)
    {
        if (sender is MenuFlyout menu && menu.Target is TabViewItem t && t.DataContext is FontItem item)
        {
            menu.AreOpenCloseAnimationsEnabled = ViewModel.AllowAnimation;
            FlyoutHelper.CreateMenu(
                menu,
                item.Font,
                CharacterRenderingOptions.CreateDefault(item.Selected, item.Font),
                this.Tag as FrameworkElement,
                new()
                {
                    ShowAdvanced = true,
                    Folder = ViewModel.Folder,
                    IsTabContext = true,
                    PreviewText = FontMap.ViewModel.Sequence
                });
        }
    }

    private void FontsTabBar_TabDroppedOutside(TabView sender, TabViewTabDroppedOutsideEventArgs args)
    {
        if (args.Item is FontItem font)
            _ = FontMapView.CreateNewViewForFontAsync(font.Font);
    }

    void ShowPrint()
    {
        DismissMenu();
        FlyoutHelper.PrintRequested();
    }

    void OpenFolder()
    {
        DismissMenu();
        _ = (new OpenFolderDialog()).ShowAsync();
    }

    void DismissMenu() => AppMenuFlyout.Hide();

    private void Button_Click(object sender, RoutedEventArgs e)
    {
        _ = SubsetterView.CreateWindowAsync(new());
    }

    void ShowCompare(List<CMFontFace> variants)
    {
        _ = QuickCompareView.CreateWindowAsync(new(false, new(variants)));
    }

    void FontCompareButton_Click(object sender, RoutedEventArgs e)
    {
        DismissMenu();
        _ = QuickCompareView.CreateWindowAsync(new(false, ViewModel.Folder));
    }

    void CollectionCompareButton_Click(object sender, RoutedEventArgs e)
    {
        _ = QuickCompareView.CreateWindowAsync(new(false) { SelectedCollection = ViewModel.SelectedCollection });
    }

    public void CharacterSearch(string s)
    {
        ViewModel.FontSearch = $"{Localization.Get("CharacterFilter")} {s}";
        FontListSearchBox.Focus(FocusState.Keyboard);
    }

    private void FontsTabBar_IsExpandedChanged(object sender, bool e)
    {
        // Hacks to allow a smooth animation.
        // 76 is the height of the expanded tab preview area
        FontMap.BottomHeight = new(e ? 76 : 0);
        FontMap.Margin = e ? new(0, 0, 0, -76) : new();
    }

    private void FontsSemanticZoom_ViewChangeStarted(object sender, SemanticZoomViewChangedEventArgs e)
    {
        this.FindName(nameof(ZoomGridView));
    }

    void BtnSettings_OnClick(object sender, RoutedEventArgs e) => ShowSettings();

    void ShowEditSuggestions()
    {
        MainDispatcher.Enqueue(async () =>
        {
            await WindowService.ReactivateMainAsync();
            ShowSettings(4);
        });
    }

    void ShowAdvancedOptions()
    {
        MainDispatcher.Enqueue(async () =>
        {
            await WindowService.ReactivateMainAsync();
            ShowSettings(7);
        });
    }

    void ShowAbout() => ShowSettings(10);

    internal void ShowSettingsInternal(int idx = 0)
    {
        // Zune theme shows settings button early right now, so to avoid
        // crashing do nothing until fonts are loaded
        if (ViewModel.IsLoadingFonts)
            return;

        DismissMenu();

        this.FindName(nameof(SettingsView));
        SettingsView.Show(
            FontMap.ViewModel.RenderingOptions,
            ViewModel.SelectedFont, idx);
        OnModalOpened();
    }






    //------------------------------------------------------
    //
    //  Navigation Presenter
    //
    //------------------------------------------------------

    private void NavSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.RemovedItems.Count == 0)
        {
            // This path is reach if the app is launched with nav bar turned off
            if (SettingsView is not null && SettingsView.IsOpen)
                this.Enqueue(()=>
                {
                    SelectNavSelectorItem(nameof(SettingsView));
                });
        }
        else if (NavSelector.SelectedItem is RadioButton { Content: NamedIcon icon })
            NavPresenter.Target = icon.Id;
    }

    private void OnPresenterNavigated(object sender, string e)
    {
        // Ensure correct target is selected on NavBar
        if (ViewModel.Settings.UseMenuNavigationBar is false || NavSelector is null)
            return;

        SelectNavSelectorItem(e);
    }

    void SelectNavSelectorItem(string tag)
    {
        var items = NavSelector.Items.OfType<RadioButton>().ToList();
        if (items.Count == 0)
            return;

        if (tag.StartsWith(nameof(SettingsView)))
            tag = "SettingsView";

        int idx = items.IndexOf(items.FirstOrDefault(r => r.Tag is string s && s == tag));
        if (idx >= 0)
            NavSelector.SelectedIndex = idx;
    }

    public void ShowSettings(int idx = 0)
    {
        if (ViewModel.IsSecondaryView)
            return; // Blocked m8

        if (idx == 0)
            NavPresenter.Target = nameof(SettingsView);
        else
            NavPresenter.Target = $"{nameof(SettingsView)}{idx}";
    }

    private void SettingsView_Closed(object sender, EventArgs e)
    {
        if (ViewModel.Settings.UseMenuNavigationBar is false)
            NavPresenter.Target = nameof(MainPage);
    }

    void UpdateMenuBar(bool animate = true)
    {
        if (ViewModel.Settings.UseMenuNavigationBar)
        {
            GoToState(nameof(MenuBarVisibleState), animate);
            if (NavItemSettings is null && !ViewModel.IsSecondaryView)
                this.FindName(nameof(NavItemSettings));

            if (NavSelector is not null && NavSelector.SelectedIndex < 0)
                NavSelector.SelectedIndex = 0;
        }
        else
        {
            GoToState(nameof(MenuBarHiddenState), animate);

            if (animate)
                ShowSettings(0);
        }
    }

    void UpdateMenuSize()
    {
        if (ViewModel.Settings.UseMenuNavigationBar is false || NavSelector is null)
            return;

        bool isCompact = this.ActualSize.X < 700;
        if (Properties.GetBoolean(NavSelector) == isCompact)
            return;

        var items = NavSelector.Items.OfType<RadioButton>().ToList();
        if (items.Count == 0)
            return;

        foreach (var item in NavSelector.Items.OfType<RadioButton>())
            HandleCompact(item);

        Properties.SetBoolean(NavSelector, isCompact);
    }

    private void NavSelector_ElementPrepared(UXRadioButtons sender, UXRadioButtonsElementPreparedEventArgs args)
    {
        if (args.Element is RadioButton item)
            HandleCompact(item);
    }

    void HandleCompact(RadioButton item)
    {
        bool isCompact = this.ActualSize.X < 700;
        if ((item.Realize().ContentTemplateRoot as Grid ?? item.GetFirstDescendantOfType<Grid>()) is Grid g
            && g.Resources.TryGetValue("CompactState", out object val)
            && val is Storyboard compact)
        {
            if (isCompact)
                compact.Begin();
            else
                compact.Stop();
        }

        if (isCompact)
        {
            var s = new Storyboard();
            s.CreateTimeline<DoubleAnimationUsingKeyFrames>(item, "Width")
                .AddKeyFrame(0, 40)
                .EnableDependentAnimations(true);
            s.CreateTimeline<DoubleAnimationUsingKeyFrames>(item, "Height")
                .AddKeyFrame(0, 40)
                .EnableDependentAnimations(true);
            s.Begin();
        }
        else
        {
            item.Width = (double)item.GetAnimationBaseValue(FrameworkElement.WidthProperty);
            item.Height = (double)item.GetAnimationBaseValue(FrameworkElement.HeightProperty);
        }
    }




    //------------------------------------------------------
    //
    //  Font Collection management
    //
    //------------------------------------------------------

    void RenameFontCollection_Click(object sender, RoutedEventArgs e)
    {
        _ = (new CreateCollectionDialog(ViewModel.SelectedCollection)).ShowAsync();
    }

    void DeleteCollection_Click(object sender, RoutedEventArgs e)
    {
        ContentDialog d = new()
        {
            Title = Localization.Get("DigDeleteCollection/Title"),
            IsPrimaryButtonEnabled = true,
            IsSecondaryButtonEnabled = true,
            PrimaryButtonText = Localization.Get("Delete"),
            SecondaryButtonText = Localization.Get("Cancel"),
        };

        d.PrimaryButtonClick += DigDeleteCollection_PrimaryButtonClick;
        _ = d.ShowAsync();
    }

    async void DigDeleteCollection_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        string name = ViewModel.SelectedCollection.Name;
        await ViewModel.FontCollections.DeleteCollectionAsync(ViewModel.SelectedCollection);
        ViewModel.RefreshFontList();

        ViewModel.Notify(Localization.Get("NotificationCollectionDeleted", name));
    }






    //------------------------------------------------------
    //
    //  Drag / Drop support
    //
    //------------------------------------------------------

    void Grid_DragOver(object sender, DragEventArgs e)
    {
        if (e.DataView.Contains(StandardDataFormats.StorageItems))
            e.AcceptedOperation = DataPackageOperation.Copy;
    }

    async void Grid_Drop(object sender, DragEventArgs e)
    {
        if (e.DataView.Contains(StandardDataFormats.StorageItems))
        {
            ViewModel.IsLoadingFonts = true;
            SettingsView?.Hide();
            try
            {
                var items = await e.DataView.GetStorageItemsAsync();
                if (await FontImporter.ImportFontsAsync(items) is FontImportResult result)
                {
                    if (result.Imported.Count > 0)
                    {
                        ViewModel.RefreshFontList();
                        ViewModel.RestoreOpenFonts();
                        ViewModel.TrySetSelectionFromImport(result);
                    }

                    ShowImportResult(result);
                }
            }
            finally
            {
                ViewModel.IsLoadingFonts = false;
            }
        }
    }

    async void OpenFont()
    {
        DismissMenu();

        if (await StorageHelper.PickOpenFileAsync(
                    FontImporter.ImportFormats.ToList(), 
                    Localization.Get("OpenFontPickerConfirm"))
            is StorageFile file)
        {
            try
            {
                ViewModel.IsLoadingFonts = true;

                if (file.FileType == ".zip")
                {
                    if (await FontImporter.LoadZipToTempFolderAsync(file) is FolderContents folder && folder.Fonts.Count > 0)
                    {
                        await MainPage.CreateWindowAsync(new(
                            Ioc.Default.GetService<IDialogService>(),
                            Ioc.Default.GetService<AppSettings>(),
                            folder));
                    }
                }
                else if (await FontImporter.LoadFromFileAsync(file) is CMFontFamily font)
                {
                    await FontMapView.CreateNewViewForFontAsync(font, file);
                }
            }
            finally
            {
                ViewModel.IsLoadingFonts = false;
            }
        }
    }

    void OnFontImportRequest(ImportMessage msg)
    {
        MainDispatcher.Enqueue(async () =>
        {
            ViewModel.IsLoadingFonts = true;
            try
            {
                if (ViewModel.InitialLoad.IsCompleted)
                {
                    ViewModel.RefreshFontList();
                }
                else
                {
                    await ViewModel.InitialLoad;
                    await Task.Delay(50);
                }

                ViewModel.TrySetSelectionFromImport(msg.Result);
            }
            finally
            {
                ViewModel.IsLoadingFonts = false;
                ShowImportResult(msg.Result);
            }
        });
    }

    void ShowImportResult(FontImportResult result)
    {
        if (result.Imported.Count == 1)
            InAppNotificationHelper.ShowNotification(this, Localization.Get("NotificationSingleFontAdded", result.Imported[0].Name), 4000);
        else if (result.Imported.Count > 1)
            InAppNotificationHelper.ShowNotification(this, Localization.Get("NotificationMultipleFontsAdded", result.Imported.Count), 4000);
        else if (result.Invalid.Count > 0)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(Localization.Get("NotificationImportFailed"));
            sb.AppendLine();
            foreach (var i in result.Invalid.Take(5))
            {
                sb.AppendLine($"{i.Item1.Name}: {i.Item2}");
            }

            if (result.Invalid.Count > 5)
                sb.Append("…");

            InAppNotificationHelper.ShowNotification(this, sb.ToString().Trim(), 4000);
        }
    }





    //------------------------------------------------------
    //
    //  Printing
    //
    //------------------------------------------------------

    public Border GetPresenter()
    {
        this.FindName(nameof(PrintPresenter));
        return PrintPresenter;
    }

    public FontMapView GetFontMap() => FontMap;

    public GridLength GetTitleBarHeight() => TitleBar.TemplateSettings.GridHeight;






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
        InAppNotificationHelper.OnMessage(this, msg);

        if (msg.Data is AddToCollectionResult result
            && result.Success
            && result.Collection is not null
            && result.Collection == ViewModel.SelectedCollection)
        {
            // If we don't have thread access, it means another window has added an item to
            // the collection we're currently viewing, and we should refresh our view

            RunOnUI(() => ViewModel.RefreshFontList(ViewModel.SelectedCollection));
        }
    }






    //------------------------------------------------------
    //
    //  Composition & Animation
    //
    //------------------------------------------------------

    void Grid_Loading(FrameworkElement sender, object args)
    {
        CompositionFactory.SetThemeShadow(sender, 40, PaneRoot);
    }

    void FontListGrid_Loading(FrameworkElement sender, object args)
    {
        UpdateCollectionRowAnimation();
    }

    void UpdateAnimation()
    {
        UpdateCollectionRowAnimation();

        // Using Bindings didn't work for this for some reason so 
        // we're going to direct handle this though code.
        if (FontsTabBar?.GetFirstDescendantOfType<TabViewListView>()
            is TabViewListView view)
        {
            if (ResourceHelper.AllowAnimation)
                view.ItemContainerTransitions = TabTransitions;
            else
                view.ItemContainerTransitions = GetTransitions("N.A.", false);
        }
    }

    void UpdateCollectionRowAnimation()
    {
        CompositionFactory.SetDropInOut(
            CollectionControlBackground,
            CollectionControlItems.Children.Cast<FrameworkElement>().ToList(),
            CollectionControlRow);
    }

    void LoadingRoot_Loading(FrameworkElement sender, object args)
    {
        if (ResourceHelper.AllowAnimation is false)
            return;

        var v = sender.GetElementVisual();

        CompositionFactory.StartCentering(v);

        var group = v.Compositor.CreateAnimationGroup();
        group.CreateVector3KeyFrameAnimation(nameof(v.Scale))
            .AddKeyFrame(1, new Vector3(1.15f, 1.15f, 0))
            .SetDuration(0.35);
        group.Add(CompositionFactory.CreateFade(v.Compositor, 0, null, 350));

        sender.SetHideAnimation(group);

        // Animate in Loading items
        CompositionFactory.PlayEntrance(LoadingStack.Children.ToList(), 60);

        // TODO : What if TypeRamp view loads first
    }
}

public partial class MainPage
{
    internal void RestoreTitleBar()
    {
        TitleBar.IsDragTarget = true;
        TitleBarHelper.SetTitleBar(TitleBar);
    }

    public static Task CreateWindowAsync(MainViewModelArgs args)
    {
        static FrameworkElement CreateView(MainViewModelArgs a) 
            => new MainPage (a);

        return Ioc.Default.ViewService().CreateViewAsync(() => CreateView(args), false);
    }
}

[DependencyProperty<string>("Target")]
[DependencyProperty<MainViewModel>("ViewModel")]
[DependencyProperty<MainPage>]
public partial class MainPresenter : ContentControl
{
    public ICommand SettingsRequestedCommand;

    private FrameworkElement _mainContent = null;

    public event EventHandler<string> Navigated;

    public MainPresenter()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Stretch;
        Properties.SetClipToBounds(this, true);
    }

    partial void OnMainPageChanged(MainPage o, MainPage n)
    {
        _mainContent = n.GetFirstDescendantOfType<ExtendedSplitView>();
        n.ViewModel.IsActiveView = true;
    }

    partial void OnTargetChanged(string oldValue, string newValue)
    {
        if (oldValue is not null && oldValue.StartsWith(nameof(SettingsView)) && !newValue.StartsWith(nameof(SettingsView)))
            MainPage.SettingsView?.Hide();

        if (newValue == nameof(MainPage))
        {
            Content = _mainContent;
            MainPage?.RestoreTitleBar();
            CompositionFactory.PlayEntrance([_mainContent], 0, 200);

            // Re-assert MainPage's titlebar after layout & old view unload complete so UWP
            // reliably re-registers the drag region.
            this.Enqueue(() =>
            {
                if (Target == nameof(MainPage))
                    MainPage?.RestoreTitleBar();
            }, CoreDispatcherPriority.Low);
        }
        else if (newValue == nameof(QuickCompareView))
        {
            MainViewModel vm = MainPage.ViewModel;
            Content = new QuickCompareView(new(false, vm.Folder)) { IsStandalone = false };
        }
        else if (newValue == nameof(CalligraphyView))
        {
            var fvm = MainPage.GetFontMap().ViewModel;
            Content = new CalligraphyView(new(fvm.RenderingOptions, fvm.Folder)) { IsStandalone = false };
        }
        else if (newValue.StartsWith(nameof(SettingsView)) && (oldValue is null || oldValue?.StartsWith(nameof(SettingsView)) is false))
        {
            if (MainPage is not MainPage main)
                return;

            Content = null;
            int idx = 0;
            if (newValue != nameof(SettingsView))
                idx = Convert.ToInt32(newValue.Remove(0, nameof(SettingsView).Length));

            main.ShowSettingsInternal(idx);
        }

        Navigated?.Invoke(this, newValue);
    }

    protected override void OnContentChanged(object oldContent, object newContent)
    {
        if (oldContent is null && newContent is ExtendedSplitView nc)
            _mainContent ??= nc;

        if (oldContent is ExtendedSplitView esv)
            esv.UpdateAnimationStates(false);

        if (GetVM(oldContent) is { } ov)
            ov.IsActiveView = false;

        base.OnContentChanged(oldContent, newContent);

        if (GetVM(newContent) is { } nv)
            nv.IsActiveView = true;




        ViewModelBase GetVM(object obj)
        {
            if (obj is ExtendedSplitView e)
                return MainPage?.ViewModel;

            if (obj is ViewBase view)
                return view.GetViewModel();

            return null;
        }
    }
}
