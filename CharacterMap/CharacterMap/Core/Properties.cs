using CharacterMap.Controls;
using CharacterMap.Views;
using CharacterMapCX.Controls;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using System.Windows.Input;
using Windows.Foundation.Collections;
using Windows.System;
using Windows.UI;
using Windows.UI.Composition;
using Windows.UI.Core;
using Windows.UI.Text;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Core.Direct;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Documents;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Markup;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Animation;
using Windows.UI.Xaml.Shapes;

namespace CharacterMap.Core;

public enum MaterialCornerStyle
{
    None,
    Small,
    Default,
    Circular,
    FlatLeft,
    FlatRight,
}

/// <summary>
/// XAML Attached Properties
/// </summary>
[Bindable]
[AttachedProperty<BasicFontFilter>("Filter")]  // Used to apply a filter to MenuFlyoutItem's on the filter list */
[AttachedProperty<TypographyFeatureInfo>("Typography")] // Helper to apply TypographyFeatureInfo to a TextBlock */
[AttachedProperty<DWriteTypographyCollection>("TypographyCollection")] // Helper to apply DWriteTypographyCollection to a TextBlock */
[AttachedProperty<CharacterRenderingOptions>("Options")] // Applies CharacterRenderingOptions to a DirectText control
[AttachedProperty<bool>("ClipToBounds")] // Clips an element using a blank Composition InsetClip
[AttachedProperty<Thickness>("InsetClip")] // Applies a composition InsetClip with the given insets
[AttachedProperty<bool>("IsMouseInputEnabled")] // Enables Mouse & Touch input on an InkCanvas
[AttachedProperty<InkToolbarToolButton>("DefaultTool")] // Sets the default tool for an InkToolbar
[AttachedProperty<string>("Uppercase", "string.Empty")] // Sets text on a TextBlock in UpperCase
[AttachedProperty<string>("StyleKey")]
[AttachedProperty<string>("IconString")]
[AttachedProperty<IconElement>("Icon")]
[AttachedProperty<DevOption>]
[AttachedProperty<FlyoutBase>("TargetContextFlyout")]
[AttachedProperty<bool>("SetContextFlyoutContext")]
[AttachedProperty<TransitionCollection>("ItemContainerTransitions")]
[AttachedProperty<TransitionCollection>("ChildrenTransitions")]
[AttachedProperty<bool>("UseAttachedStates")] // Allows an element to run Storyboards from it's own resources on VisualState events
[AttachedProperty<bool>("SetContainerBackgroundTransition")] // Helper property for ItemContainerBackgroundTransition
[AttachedProperty<BrushTransition>("ItemContainerBackgroundTransition")] // When attached to a ListView, automatically sets ItemContainer BackgroundTransitions
[AttachedProperty<FrameworkElement>("PopupRoot")]
[AttachedProperty<bool>("SupportAnimatedIcon")] // Enables automated AnimatedIcon support
[AttachedProperty<bool>("UseStandardReposition")] // Enables automatic layout translation animations
[AttachedProperty<double>("ClickAnimationOffset", -2d)] // Enables pointer animations
[AttachedProperty<string>("ClickAnimation")] // Enables pointer animations
[AttachedProperty<double>("PointerAnimationOffset", -2d)] // Enables pointer animations
[AttachedProperty<string>("PointerOverAnimation")] // Enables pointer animations
[AttachedProperty<string>("PointerPressedAnimation")] // Enables pointer animations
[AttachedProperty<bool>("UseExpandContractAnimation")] // Enables Expand/Contract animation on Flyout controls
[AttachedProperty<bool>("ResetScrollOnOpen")] // Scrolls Flyout to top when opened
[AttachedProperty<FlyoutBase>("Flyout")] // Attaches a Flyout on any ButtonBase that opens on click
[AttachedProperty<bool>("IsCompact")] // Sets a TabViewItem to compact state
[AttachedProperty<bool>("IsTabOpenAnimationEnabled")] // Sets a tab open animation on a TabView
[AttachedProperty<bool>("DisableTranslation")] // Fixes flyout animation error
[AttachedProperty<bool>("DisableShadow")] // Turns off popup shadow
[AttachedProperty<bool>("RequireOpenTab")] // Sets a require open tab on a TabView
[AttachedProperty<double>("RenderScale", 1d)] // Sets CompositeTransform ScaleX/Y
[AttachedProperty<double>("Rotation", 0d)] // Sets RotationAngleInDegrees on elements handout visual
[AttachedProperty<KeyTime>("RotationTransition", "KeyTime.FromTimeSpan(TimeSpan.Zero)")] // Sets transition duration for changes to elements handout visual RotationAngleInDegrees property
[AttachedProperty<string>("Text")] // Sets the text on a RichEditBox
[AttachedProperty<FontStretch>("FontStretch", FontStretch.Normal)] // Sets the FontStretch on a RichEditBox
[AttachedProperty<FontStyle>("FontStyle", FontStyle.Normal)] // Sets the FontStyle on a RichEditBox
[AttachedProperty<FontWeight>("FontWeight", "FontWeights.Normal")] // Sets the FontWeight on a RichEditBox
[AttachedProperty<FontFamily>] // Sets the FontFamily on a RichEditBox
[AttachedProperty<string>("ToolTipMemberPath")] // PropertyPath on an ItemContainer's Content to use as the ItemContainer's ToolTip
[AttachedProperty<DataTemplate>("LazyToolTipTemplate")] // ToolTip DataTemplate for ItemsControl
[AttachedProperty<DataTemplate>("ToolTipTemplate")] // ToolTip DataTemplate for ItemsControl
[AttachedProperty<PlacementMode>("ToolTipPlacement", PlacementMode.Mouse)]
[AttachedProperty<object>("ToolTip")] // Sets ToolTip with default Theme style
[AttachedProperty<string>("ToolTipStyleKey")] // Helper to attempt force-overriding ToolTip style that is broken by MUXC
[AttachedProperty<string>("GridDefinitions", "string.Empty")]
[AttachedProperty<string>("Hyperlink")] // Adds clickable hyperlink behaviour to ButtonBase
[AttachedProperty<CoreCursorType>("Cursor", CoreCursorType.Arrow)]
[AttachedProperty<FrameworkElement>("Receiver")] // Adds a receiver to ThemeShadow.Receivers
[AttachedProperty<double>("Depth")] // Sets UIElement.Translation.Z
[AttachedProperty<object>("PreviewStringTrigger")] // Sets a contextually aware preview string to Font List ToolTip
[AttachedProperty<bool>("IsContainerEnabled", true)] // Is the parent ItemContainer enabled?
[AttachedProperty<MaterialCornerStyle>("MaterialCornerStyle", MaterialCornerStyle.None)]
[AttachedProperty<ThemeIcon>]
[AttachedProperty<bool>("UseZoomHelper")]
[AttachedProperty<ZoomHelper>]
[AttachedProperty<BrushTransition>("BackgroundTransition")]
[AttachedProperty<System.Windows.Input.ICommand>("ItemClickCommand")] // Adds an ItemClick command to ListViewBase
[AttachedProperty<bool>("CompositeTransform")] // Ensures a composite transform exists on a FrameworkElement. Useful if a Storyboard is targetting it.
[AttachedProperty<object>("Target")] // Sets Storyboard TargetName and TargetProperty using VisualState setter syntax
[AttachedProperty<object>("Value")] // Clears all keyframes and adds an instant value to a keyframe animation
[AttachedProperty<VisualStateGroup>("CreateReversed")] // Automatically generated a reversed VisualStateTransition
[AttachedProperty<EasingFunctionBase>("ReverseEasing")]
[AttachedProperty<double>("ReverseSpeedRatio", double.NaN)]
[AttachedProperty<bool>("EnableStandardFadeInOut")]
[AttachedProperty<Dictionary<string, BindingBase>>("BindingCache", IsReadOnly = true)] // Not currently used
[AttachedProperty<HorizontalAlignment>("HeaderHorizontalAlignment")]
[AttachedProperty<Uri>("FontUri")] // Sets Glyphs.FontUri which cannot be set in XAML
[AttachedProperty<bool>("CloseOnInvoke")]
[AttachedProperty<bool>("EnableAutoScaleAnimation")]
[AttachedProperty<SolidColorBrush>] // Generic property store
[AttachedProperty<Color>] // Generic property store
[AttachedProperty<Double>] // Generic property store
[AttachedProperty<Boolean>] // Generic property store
[AttachedProperty<string>("Name")] // Generic property store
[AttachedProperty<object>("Tag")] // Generic property store
[AttachedProperty<object>("Content")] // Generic property store
[AttachedProperty<double>("FontSize")] // Generic property store
[AttachedProperty<object>("Footer")] // Generic object storage. Intended for List footers.
public partial class Properties : DependencyObject
{
    #region BindingCache

    static T GetCachedBinding<T>(DependencyObject d, string key, Func<BindingBase> create) where T : BindingBase
    {
        if (GetBindingCache(d) is not { } cache)
        {
            cache = new Dictionary<string, BindingBase>();
            SetBindingCache(d, cache);
        }

        if (!cache.TryGetValue(key, out BindingBase binding))
            cache[key] = binding = create.Invoke();

        return (T)binding;
    }

    #endregion



    #region FILTER 

    static partial void OnFilterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is MenuFlyoutItem item && e.NewValue is BasicFontFilter f)
        {
            item.CommandParameter = f;
            item.Text = f.DisplayTitle;
        }
    }

    #endregion

    #region TYPOGRAPHY

    static partial void OnTypographyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBlock t)
        {
            TypographyFeatureInfo i = e.NewValue as TypographyFeatureInfo;
            XamlDirect x = XamlDirect.GetDefault();
            IXamlDirectObject p = x.GetXamlDirectObject(t);
            CharacterGridView.UpdateTypography(x, p, i);
        }
    }

    static partial void OnTypographyCollectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBlock t)
        {
            DWriteTypographyCollection col = e.NewValue as DWriteTypographyCollection;
            XamlDirect x = XamlDirect.GetDefault();
            IXamlDirectObject p = x.GetXamlDirectObject(t);
            CharacterGridView.UpdateTypography(x, p, col);

            // Clear default-on Typography attached properties via DependencyObject.ClearValue
            // (XamlDirect.ClearProperty throws ArgumentException for Typography_* indices)
            // when they are not explicitly overridden in the collection.
            ClearDefaultOnTypographyIfUnset(t, col);

            // UWP CTextBlock keeps a stale DWrite shaping cache when default-on Typography
            // properties (like StandardLigatures) revert to default until Text changes.
            RefreshTextBlockShaping(t);
            t.InvalidateMeasure();
        }
    }

    internal static void ClearDefaultOnTypographyIfUnset(TextBlock t, DWriteTypographyCollection col)
    {
        bool hasStandardLigatures = false;
        bool hasContextualLigatures = false;
        bool hasContextualAlternates = false;
        bool hasKerning = false;

        if (col is { FeatureCount: > 0 })
        {
            foreach (DWriteTypographyFeature item in col.Features)
            {
                switch (item.Name)
                {
                    case DWriteTypographyFeatureName.StandardLigatures:
                        hasStandardLigatures = true;
                        break;
                    case DWriteTypographyFeatureName.ContextualLigatures:
                        hasContextualLigatures = true;
                        break;
                    case DWriteTypographyFeatureName.ContextualAlternates:
                        hasContextualAlternates = true;
                        break;
                    case DWriteTypographyFeatureName.Kerning:
                        hasKerning = true;
                        break;
                }
            }
        }

        if (!hasStandardLigatures)
            t.ClearValue(Typography.StandardLigaturesProperty);
        if (!hasContextualLigatures)
            t.ClearValue(Typography.ContextualLigaturesProperty);
        if (!hasContextualAlternates)
            t.ClearValue(Typography.ContextualAlternatesProperty);
        if (!hasKerning)
            t.ClearValue(Typography.KerningProperty);
    }

    internal static void RefreshTextBlockShaping(TextBlock t)
    {
        if (t.GetBindingExpression(TextBlock.TextProperty) is { ParentBinding: Binding b } be)
        {
            if (!string.IsNullOrEmpty(b.ElementName) && be.DataItem is null)
                return;

            Binding rebound = new()
            {
                Path = b.Path,
                Mode = b.Mode,
                Converter = b.Converter,
                ConverterParameter = b.ConverterParameter,
                ConverterLanguage = b.ConverterLanguage,
                FallbackValue = b.FallbackValue,
                TargetNullValue = b.TargetNullValue,
                UpdateSourceTrigger = b.UpdateSourceTrigger
            };

            if (!string.IsNullOrEmpty(b.ElementName))
                rebound.Source = be.DataItem;
            else if (b.Source is not null)
                rebound.Source = b.Source;
            else if (b.RelativeSource is not null)
                rebound.RelativeSource = b.RelativeSource;

            t.ClearValue(TextBlock.TextProperty);
            t.SetBinding(TextBlock.TextProperty, rebound);
        }
        else if (!string.IsNullOrEmpty(t.Text))
        {
            string current = t.Text;
            t.Text = string.Empty;
            t.Text = current;
        }
    }

    #endregion

    #region CLIP TO BOUNDS

    static partial void OnClipToBoundsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f)
        {
            var v = f.GetElementVisual();
            if (e.NewValue is true)
                v.Clip = v.Compositor.CreateInsetClip();
            else
                v.Clip = null;
        }
    }

    #endregion

    #region InsetClip

    static partial void OnInsetClipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f && e.NewValue is Thickness t)
        {
            Visual v = f.GetElementVisual();
            if (t.Left != 0 || t.Right != 0 || t.Top != 0 || t.Bottom != 0)
                v.Clip = v.Compositor.CreateInsetClip((float)t.Left, (float)t.Top, (float)t.Right, (float)t.Bottom);
            else
                v.Clip = null;
        }
    }

    #endregion

    #region IsMouseInputEnabled

    static partial void OnIsMouseInputEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is InkCanvas c)
        {
            if (e.NewValue is bool b && b)
                c.InkPresenter.InputDeviceTypes =
                    CoreInputDeviceTypes.Mouse |
                    CoreInputDeviceTypes.Touch |
                    CoreInputDeviceTypes.Pen;
            else
                c.InkPresenter.InputDeviceTypes = CoreInputDeviceTypes.Pen;
        }
    }

    #endregion

    #region Options

    static partial void OnOptionsChanged(DependencyObject s, DependencyPropertyChangedEventArgs e)
    {
        if (s is DirectText d)
        {
            d.BlockUpdates = true;

            if (e.NewValue is CharacterRenderingOptions o)
            {
                d.Axis = o.Axis;
                d.FallbackFont = Converters.GetFontFallback();
                d.FontFace = o.FontFace;
                d.FontFamily = (FontFamily)XamlBindingHelper.ConvertValue(typeof(FontFamily), o.Face.Source);
                d.FontStretch = o.FontFace.Properties.Stretch;
                d.FontStyle = o.FontFace.Properties.Style;
                d.FontWeight = o.FontFace.Properties.Weight;
                d.StyleSimulations = o.FontFace.Properties.Simulations;
                d.Typography = o.DXTypography;
                d.TypographyCollection = o.TypographyCollection;
                d.ColorRenderOption = o.ColorRenderOption;
            }
            else
            {
                d.ClearValue(DirectText.AxisProperty);
                d.ClearValue(DirectText.FallbackFontProperty);
                d.ClearValue(DirectText.FontFaceProperty);
                d.ClearValue(DirectText.FontFamilyProperty);
                d.ClearValue(DirectText.FontStretchProperty);
                d.ClearValue(DirectText.FontStyleProperty);
                d.ClearValue(DirectText.FontWeightProperty);
                d.ClearValue(DirectText.StyleSimulationsProperty);
                d.ClearValue(DirectText.IsColorFontEnabledProperty);
                d.ClearValue(DirectText.TypographyProperty);
                d.ClearValue(DirectText.TypographyCollectionProperty);
                d.ClearValue(DirectText.ColorRenderOptionProperty);
            }

            d.Update();
        }
        else if (s is TextBlock t)
        {
            if (e.NewValue is CharacterRenderingOptions o)
            {
                t.FontFamily = (FontFamily)XamlBindingHelper.ConvertValue(typeof(FontFamily), o.Face.DisplaySource);
                t.FontStretch = o.Face.DirectWriteProperties.Stretch;
                t.FontStyle = o.Face.DirectWriteProperties.Style;
                t.FontWeight = o.Face.DirectWriteProperties.Weight;
                t.IsColorFontEnabled = o.ColorRenderOption != DWriteColorRenderOption.Monochrome;
                SetTypographyCollection(t, o.TypographyCollection);
            }
            else
            {
                t.ClearValue(Properties.TypographyProperty);
                t.ClearValue(Properties.TypographyCollectionProperty);
                t.ClearValue(TextBlock.FontFamilyProperty);
                t.ClearValue(TextBlock.FontStretchProperty);
                t.ClearValue(TextBlock.FontStyleProperty);
                t.ClearValue(TextBlock.FontWeightProperty);
                t.ClearValue(TextBlock.IsColorFontEnabledProperty);
            }
        }
        else if (s is FontGlyphs f)
        {
            if (e.NewValue is CharacterRenderingOptions o)
            {
                f.FontFace = o.FontFace;
                f.FontSize = o.FontSize;
                f.StyleSimulations = o.FontFace.Properties.Simulations;
                f.IsColorFontEnabled = o.ColorRenderOption != DWriteColorRenderOption.Monochrome;
                f.Typography = o.TypographyCollection;
            }
            else
            {
                f.ClearValue(FontGlyphs.FontFaceProperty);
                f.ClearValue(FontGlyphs.FontSizeProperty);
                f.ClearValue(FontGlyphs.StyleSimulationsProperty);
                f.ClearValue(FontGlyphs.IsColorFontEnabledProperty);
                f.ClearValue(FontGlyphs.TypographyProperty);
                f.ClearValue(FontGlyphs.IsTextShapingEnabledProperty);
            }
        }
    }

    #endregion

    #region DEFAULT TOOL

    static partial void OnDefaultToolChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is InkToolbar t && e.NewValue is InkToolbarToolButton b)
            t.ActiveTool = b;
    }

    #endregion

    #region TabViewItem IsCompact

    static partial void OnIsCompactChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TabViewItem item && e.NewValue is bool b)
        {
            VisualStateManager.GoToState(item, b ? "CollapsedTabState" : "FullTabState", ResourceHelper.AllowAnimation);

            if (b)
                item.MaxWidth = 60;
            else
                item.ClearValue(TabViewItem.MaxWidthProperty);
        }
    }

    #endregion

    #region IsTabOpenAnimationEnabled

    static partial void OnIsTabOpenAnimationEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TabView tabs && e.NewValue is bool b)
        {
            // We can only configure animation if the TabView template is loaded.
            // Check that it is, or wait until it is.
            if (tabs.GetFirstDescendantOfType<TabViewListView>() is ListView list)
                ConfigureAnimations(tabs, b);
            else
            {
                tabs.Loaded -= Tabs_Loaded;
                tabs.Loaded += Tabs_Loaded;
            }

            static void Tabs_Loaded(object sender, RoutedEventArgs e)
            {
                if (sender is TabView t)
                    ConfigureAnimations(t, Properties.GetIsTabOpenAnimationEnabled(t));
            }


            static void ConfigureAnimations(TabView view, bool enabled)
            {
                view.Loaded -= Tabs_Loaded;

                List<WeakReference> _tooAdd = new();

                if (view.GetFirstDescendantOfType<TabViewListView>() is ListView list)
                {
                    list.Items.VectorChanged -= Items_VectorChanged;
                    list.ContainerContentChanging -= List_ContainerContentChanging;

                    if (enabled)
                    {
                        list.Items.VectorChanged += Items_VectorChanged;
                        list.ContainerContentChanging += List_ContainerContentChanging;
                    }

                    void Items_VectorChanged(IObservableVector<object> sender, IVectorChangedEventArgs eargs)
                    {
                        if (ResourceHelper.AllowAnimation is false)
                            return;

                        // TabView sometimes decides to give new item containers to existing items already 
                        // in view, and we want to make sure to only animate items that a re new, so make
                        // a record of them.
                        if (eargs.CollectionChange == CollectionChange.ItemInserted)
                            _tooAdd.Add(new WeakReference(sender[(int)eargs.Index]));
                    }

                    void List_ContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
                    {
                        // Manually trigger the animation every time the tab content changes
                        if (args.Item is not null
                            && args.ItemContainer is not null
                            && ResourceHelper.AllowAnimation
                            && _tooAdd.FirstOrDefault(r => r.IsAlive && r.Target == args.Item) is WeakReference itemRef)
                        {
                            _tooAdd.Remove(itemRef);

                            // We animate the first child because if we animate the TabItem itself hit-testing
                            // will break.
                            var child = args.ItemContainer.GetFirstDescendantOfType<FrameworkElement>();
                            Visual v = child.EnableCompositionTranslation().GetElementVisual();

                            // Get the animation from cache
                            v.StartAnimation(v.GetCached("_tbopai", () =>
                            {
                                return v.CreateVector3KeyFrameAnimation(CompositionFactory.TRANSLATION)
                                            .SetDelayBehavior(AnimationDelayBehavior.SetInitialValueBeforeDelay)
                                            .SetDelayTime(0.05)
                                            .AddKeyFrame(0, 0, 60)
                                            .AddKeyFrame(1, 0, 0)
                                            .SetDuration(0.325);
                            }));
                        }

                        // Clean up WeakReferences
                        foreach (var item in _tooAdd.ToList())
                            if (item.IsAlive is false)
                                _tooAdd.Remove(item);

                        // Quick hack to apply GetRequireOpenTab states if only one tab is open by default
                        if (args.ItemContainer is not null
                            && sender.Items.Count == 1
                            && GetRequireOpenTab(view))
                            VisualStateManager.GoToState(args.ItemContainer, "CloseButtonDisabledState", ResourceHelper.AllowAnimation);
                    }
                }
            }
        }
    }


    #endregion

    #region RequireOpenTab

    static partial void OnRequireOpenTabChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TabView tabs)
        {
            tabs.TabItemsChanged -= TabItemsChanged;
            tabs.TabItemsChanged += TabItemsChanged;
        }

        static void TabItemsChanged(TabView sender, IVectorChangedEventArgs args)
        {
            var items = sender.GetFirstLevelDescendantsOfType<TabViewItem>().ToList();
            if (GetRequireOpenTab(sender) && sender.TabItems.Count == 1)
            {
                foreach (var item in items)
                    VisualStateManager.GoToState(item, "CloseButtonDisabledState", ResourceHelper.AllowAnimation);
            }
            else
            {
                foreach (var item in items)
                    VisualStateManager.GoToState(item, "CloseButtonEnabledState", ResourceHelper.AllowAnimation);
            }
        }
    }

    #endregion

    #region TargetContextFlyout

    static partial void OnTargetContextFlyoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f)
        {
            f.ContextRequested -= ContextRequested;
            f.ContextRequested += ContextRequested;
        }

        static void ContextRequested(UIElement sender, Windows.UI.Xaml.Input.ContextRequestedEventArgs args)
        {
            if (GetTargetContextFlyout(sender) is FlyoutBase f)
            {
                if (GetSetContextFlyoutContext(sender) && f is MenuFlyout menu)
                {
                    object dataContext = ((FrameworkElement)sender).DataContext;
                    if (dataContext is null && sender is SelectorItem item)
                        dataContext = item.Content;
                    menu.SetItemsDataContext(dataContext);
                }
                
                args.TryGetPosition(sender, out Windows.Foundation.Point p);
                f.ShowAt(sender, new() { Position = p });
            }
        }
    }

    #endregion

    #region UseExpandContractAnimation

    static partial void OnUseExpandContractAnimationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FlyoutBase f)
        {
            f.ShouldConstrainToRootBounds = false;

            f.Opened -= F_Opened;
            f.Opened += F_Opened;

            f.Closing -= F_Closing;
            f.Closing += F_Closing;

            if (e.NewValue is bool b)
                f.AreOpenCloseAnimationsEnabled = false;
        }

        /* 
         * N.B: Ideally these animations would be implemented using UIElement.SetShowAnimation(...)
         *      and UIElement.SetHideAnimation(...), however this can cause an infinite loop lock-up
         *      at the kernel level for some reason so we must manually play and control the animations.
         */

        static void F_Closing(FlyoutBase sender, FlyoutBaseClosingEventArgs args)
        {
            FrameworkElement p = sender.GetPresenter();

            // 1. Check if we actually need to start an animation
            if (p is null
                || ResourceHelper.AllowAnimation is false
                || (p.Tag is string t && t == "Closed"))
                return;

            args.Cancel = true;

            // 2. If already closing, let the existing animation finish
            if (p.Tag is string tg && tg == "Closing")
                return;

            p.Tag = "Closing";

            var target = (FrameworkElement)VisualTreeHelper.GetChild(p, 0);
            Visual v = target.GetElementVisual();

            v.Compositor.CreateScopedBatch(CompositionBatchTypes.Animation,
                b =>
                {
                    var popClose = v.GetCached("UECPopupContract", () =>
                    {
                        var ease = v.GetCached("ExitEase",
                            () => v.Compositor.CreateCubicBezierEasingFunction(0.7f, 0.0f, 1.0f, 0.5f));

                        var scale = v.CreateVector3KeyFrameAnimation(nameof(Visual.Scale))
                                        .AddScaleKeyFrame(0, 1)
                                        .AddKeyFrame(1.0f, "Vector3(Min(0.01, 20.0 / this.Target.Size.X), Min(0.01, 20.0 / this.Target.Size.Y), 1.0)", ease)
                                        .SetDuration(0.15);

                        var step = v.Compositor.CreateStepEasingFunction();
                        step.IsFinalStepSingleFrame = true;

                        var op = v.CreateScalarKeyFrameAnimation(nameof(Visual.Opacity))
                                    .AddKeyFrame(1, 0, step)
                                    .SetDuration(0.13);

                        return v.Compositor.CreateAnimationGroup(scale, op);
                    });

                    v.StartAnimation(popClose);
                },
                b =>
                {
                    if ((string)p.Tag == "Closing")
                    {
                        p.Tag = "Closed";
                        sender.Hide();
                    }
                });
        }

        static void F_Opened(object sender, object e)
        {
            if ((sender is FlyoutBase flyout
                && flyout.GetPresenter() is FrameworkElement presenter) is false)
                return;

            Visual v = presenter.GetElementVisual();
            presenter.Tag = "Opening"; 
            
            var target = (FrameworkElement)VisualTreeHelper.GetChild(presenter, 0);
            v = target.GetElementVisual();

            // 1. Disable animation if turned off
            if (GetUseExpandContractAnimation(flyout) is false
                || ResourceHelper.AllowAnimation is false)
            {
                presenter.SetHideAnimation(null);
                v.Scale = new(1f);
                v.Opacity = 1;
                presenter.Tag = "Open";
                return;
            }

            // 2. Set scale origin
            if (v.Scale.X == 1) // If animation has played previously scale will not be 1
            {
                if (presenter.RenderTransformOrigin.X != 0 || presenter.RenderTransformOrigin.Y != 0)
                {
                    CompositionFactory.StartCentering(
                        v, (float)presenter.RenderTransformOrigin.X, (float)presenter.RenderTransformOrigin.Y);
                }
            }
            
           

            // 3. Create Expand animation and play it
            var popOpen = v.GetCached("UECPopupExpand", () =>
            {
                BackEase ease = new BackEase { Amplitude = 0.2, EasingMode = EasingMode.EaseOut };

                var scale = v.CreateVector3KeyFrameAnimation(nameof(Visual.Scale))
                        .AddKeyFrame(0.0f, "Vector3(Min(0.01, 20.0 / this.Target.Size.X), Min(0.01, 20.0 / this.Target.Size.Y), 1.0)")
                        .AddScaleKeyFrame(1, 1, v.Compositor.CreateEase(ease))
                        .SetDuration(0.35);

                var op = v.CreateScalarKeyFrameAnimation(nameof(Visual.Opacity))
                    .SetDuration(0.1)
                    .AddKeyFrame(0, 1)
                    .AddKeyFrame(1, 1);

                return v.Compositor.CreateAnimationGroup(scale, op);
            });

            v.StartAnimation(popOpen);


            //double startScaleX = target.ActualWidth > 0 ? Math.Min(0.01, 20.0 / target.ActualWidth) : 0.01;
            //double startScaleY = target.ActualHeight > 0 ? Math.Min(0.01, 20.0 / target.ActualHeight) : 0.01;

            //BackEase ease = new() { Amplitude = 0.2, EasingMode = EasingMode.EaseOut };

            //Storyboard sb = new();
            //sb.CreateTimeline<DoubleAnimationUsingKeyFrames>(target, Helpers.TargetProperty.CompositeTransform.ScaleX)
            //    .AddKeyFrame(0, startScaleX)
            //    .AddKeyFrame(0.35, 1, ease);

            //sb.CreateTimeline<DoubleAnimationUsingKeyFrames>(target, Helpers.TargetProperty.CompositeTransform.ScaleY)
            //    .AddKeyFrame(0, startScaleY)
            //    .AddKeyFrame(0.35, 1, ease);

            //sb.CreateTimeline<DoubleAnimationUsingKeyFrames>(target, Helpers.TargetProperty.Opacity)
            //    .AddKeyFrame(0, 1)
            //    .AddKeyFrame(0.1, 1);

            //sb.Begin();
        }
    }

    #endregion

    #region ResetScrollOnOpen

    static partial void OnResetScrollOnOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FlyoutBase f)
        {
            f.Opening -= F_Opened;

            if (e.NewValue is bool b && b)
                f.Opening += F_Opened;
        }

        static void F_Opened(object sender, object e)
        {
            if (sender is FlyoutBase flyout
                && flyout.GetRoot() is FrameworkElement content)
            {
                ScrollViewer scroll = content as ScrollViewer ?? content.GetFirstDescendantOfType<ScrollViewer>();
                scroll?.ScrollToVerticalOffset(0);
            }
        }
    }

    #endregion

    #region Flyout

    static partial void OnFlyoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ButtonBase b)
        {
            b.Click -= ButtonFlyoutClick;
            b.Click += ButtonFlyoutClick;

            static void ButtonFlyoutClick(object sender, RoutedEventArgs e)
            {
                if (sender is ButtonBase b && GetFlyout(b) is FlyoutBase fly)
                {
                    // Provide a refernce a content can access the flyout from
                    if (fly is Flyout flyout)
                        Properties.SetTag(flyout.Content, flyout);

                    fly.ShowAt(b);
                }
            }
        }
        else if (d is ListViewBase lvb)
        {
            lvb.ItemClick -= LvbItemClick;
            lvb.ItemClick += LvbItemClick;

            static void LvbItemClick(object sender, ItemClickEventArgs e)
            {
                if (sender is ListViewBase l
                    && GetFlyout(l) is FlyoutBase flyout
                    && l.ContainerFromItem(e.ClickedItem) is SelectorItem s)
                {
                    if (flyout is MenuFlyout menu)
                        menu.SetCommandParameters(e.ClickedItem).SetItemsDataContext(e.ClickedItem);

                    flyout.ShowAt(s);
                }
            }
        }
    }

    #endregion

    #region UseStandardReposition

    static partial void OnUseStandardRepositionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f && e.NewValue is bool b)
        {
            if (b)
                CompositionFactory.SetStandardReposition(f);
            else
                CompositionFactory.DisableStandardReposition(f);
        }
    }

    #endregion

    #region SupportAnimatedIcon

    static partial void OnSupportAnimatedIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs a)
    {
        if (d is FrameworkElement e)
        {
            AnimatedIcon.SetState(e, "Normal");

            e.RemoveHandler(UIElement.PointerPressedEvent, (PointerEventHandler)PointerPressed);
            e.RemoveHandler(UIElement.PointerReleasedEvent, (PointerEventHandler)PointerReleased);

            e.PointerEntered -= PointerEntered;
            e.PointerExited -= PointerReleased;

            if (a.NewValue is bool b && b)
            {
                e.AddHandler(FrameworkElement.PointerPressedEvent, new PointerEventHandler(PointerPressed), true);
                e.AddHandler(FrameworkElement.PointerReleasedEvent, new PointerEventHandler(PointerReleased), true);

                e.PointerEntered += PointerEntered;
                e.PointerExited += PointerReleased;
            }
        }

        static void PointerPressed(object sender, Windows.UI.Xaml.Input.PointerRoutedEventArgs e)
        {
            if (ResourceHelper.AllowAnimation)
                AnimatedIcon.SetState((FrameworkElement)sender, "Pressed");
        }

        static void PointerEntered(object sender, PointerRoutedEventArgs e)
        {
            if (ResourceHelper.AllowAnimation)
                AnimatedIcon.SetState((FrameworkElement)sender, "PointerOver");
        }

        static void PointerReleased(object sender, Windows.UI.Xaml.Input.PointerRoutedEventArgs e)
        {
            AnimatedIcon.SetState((FrameworkElement)sender, "Normal");
        }
    }

    #endregion

    #region AttachedStates

    static partial void OnUseAttachedStatesChanged(DependencyObject d, DependencyPropertyChangedEventArgs a)
    {
        if (d is FrameworkElement e)
        {
            e.RemoveHandler(UIElement.PointerPressedEvent, (PointerEventHandler)PointerPressed);
            e.RemoveHandler(UIElement.PointerReleasedEvent, (PointerEventHandler)PointerReleased);

            e.PointerEntered -= PointerEntered;
            e.PointerExited -= PointerExited;

            if (a.NewValue is bool b && b)
            {
                e.AddHandler(FrameworkElement.PointerPressedEvent, new PointerEventHandler(PointerPressed), true);
                e.AddHandler(FrameworkElement.PointerReleasedEvent, new PointerEventHandler(PointerReleased), true);

                e.PointerEntered += PointerEntered;
                e.PointerExited += PointerExited;
            }

            static bool TryStartState(FrameworkElement e, string key)
            {
                if (ResourceHelper.Get<Storyboard>(e, key) is Storyboard state)
                {
                    state.Begin();
                    if (ResourceHelper.AllowAnimation is false)
                        state.SkipToFill();
                    return true;
                }

                return false;
            }

            static void PointerPressed(object sender, Windows.UI.Xaml.Input.PointerRoutedEventArgs _)
            {
                if (sender is FrameworkElement e && Properties.GetUseAttachedStates(e))
                    TryStartState(e, "Pressed");
            }

            static void PointerEntered(object sender, PointerRoutedEventArgs _)
            {
                if (sender is FrameworkElement e && Properties.GetUseAttachedStates(e))
                    TryStartState(e, "PointerOver");
            }

            static void PointerReleased(object sender, Windows.UI.Xaml.Input.PointerRoutedEventArgs _)
            {
                if (sender is FrameworkElement e && Properties.GetUseAttachedStates(e))
                    TryStartState(e, "Released");
            }

            static void PointerExited(object sender, Windows.UI.Xaml.Input.PointerRoutedEventArgs _)
            {
                if (sender is FrameworkElement e && Properties.GetUseAttachedStates(e))
                    TryStartState(e, "Normal");
            }
        }
    }

    #endregion

    #region UseClickAnimation

    static partial void OnClickAnimationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f)
        {
            // 1. Remove old handlers
            if (f is ButtonBase b)
                b.Click -= OnClick;

            f.RemoveHandler(UIElement.PointerReleasedEvent, (PointerEventHandler)Clicky);

            // 2. Add new handlers
            if (e.NewValue is string s && !string.IsNullOrWhiteSpace(s))
            {
                if (f is ButtonBase bu)
                    bu.Click += OnClick;
                else
                    f.AddHandler(FrameworkElement.PointerReleasedEvent, new PointerEventHandler(Clicky), true);
            }

            static void Clicky(object sender, Windows.UI.Xaml.Input.PointerRoutedEventArgs _)
            {
                if (sender is FrameworkElement e
                    && ResourceHelper.AllowAnimation
                    && ResourceHelper.SupportFluentAnimation
                    && Properties.GetClickAnimation(e) is string s
                    && !string.IsNullOrWhiteSpace(s))
                    CompButtonAnimate(e, s, GetClickAnimationOffset(e));
            }

            static void OnClick(object sender, RoutedEventArgs _)
            {
                if (sender is FrameworkElement e
                     && ResourceHelper.AllowAnimation
                     && ResourceHelper.SupportFluentAnimation
                     && Properties.GetClickAnimation(e) is string s
                     && !string.IsNullOrWhiteSpace(s))
                    CompButtonAnimate(e, s, GetClickAnimationOffset(e));
            }
        }
    }

    #endregion

    #region PointerOverAnimation

    static void CompButtonAnimate(FrameworkElement source, string key, double offset, bool over = false)
    {
        var parts = key.Split("|");
        var targets = parts[0].Split(",");

        foreach (var src in targets)
        {
            if (source.GetDescendantsOfType<FrameworkElement>()
                .FirstOrDefault(fe => fe.Name == src) is FrameworkElement target)
            {
                if (parts.Length > 1 && parts[1] == "Scale")
                {
                    Visual v = target.GetElementVisual();
                    v.StartAnimation(FluentAnimationHelper.CreatePointerUp(v));
                }
                else
                {
                    Storyboard sb = new();
                    var ease = new ElasticEase { Oscillations = 2, Springiness = 5, EasingMode = EasingMode.EaseOut };

                    bool hasPressed = string.IsNullOrEmpty(GetPointerPressedAnimation(source)) is false;
                    double duration = hasPressed ? 0.35 : 0.5;

                    // Create translate animation
                    string path = parts.Length > 1 && parts[1] == "X"
                        ? Helpers.TargetProperty.CompositeTransform.TranslateX
                        : Helpers.TargetProperty.CompositeTransform.TranslateY;

                    var t = sb.CreateTimeline<DoubleAnimationUsingKeyFrames>(target, path);
                    if (over || hasPressed is false)
                    {
                        if (offset == 0)
                            t.AddKeyFrame(0.8, offset, ease);
                        else
                            t.AddKeyFrame(0.15, offset);
                    }

                    sb.Begin();
                }
            }
        }


    }

    static partial void OnPointerOverAnimationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f)
        {
            // 1. Remove old handlers
            f.RemoveHandler(UIElement.PointerEnteredEvent, (PointerEventHandler)PointerOverEntered);
            f.RemoveHandler(UIElement.PointerExitedEvent, (PointerEventHandler)PointerOverExited);
            f.RemoveHandler(UIElement.PointerCaptureLostEvent, (PointerEventHandler)PointerOverExited);

            // 2. Add new handlers
            if (e.NewValue is string s && !string.IsNullOrWhiteSpace(s))
            {
                f.AddHandler(FrameworkElement.PointerEnteredEvent, new PointerEventHandler(PointerOverEntered), true);
                f.AddHandler(FrameworkElement.PointerExitedEvent, new PointerEventHandler(PointerOverExited), true);
                f.AddHandler(FrameworkElement.PointerCaptureLostEvent, new PointerEventHandler(PointerOverExited), true);

            }

            static void PointerOverEntered(object sender, Windows.UI.Xaml.Input.PointerRoutedEventArgs _)
            {
                if (sender is FrameworkElement e
                    && ResourceHelper.AllowAnimation
                    && ResourceHelper.SupportFluentAnimation
                    && ResourceHelper.UsePointerOverAnimations
                    && Properties.GetPointerOverAnimation(e) is string s
                    && !string.IsNullOrWhiteSpace(s))
                    CompButtonAnimate(e, s, GetPointerAnimationOffset(e), true);
            }

            static void PointerOverExited(object sender, Windows.UI.Xaml.Input.PointerRoutedEventArgs _)
            {
                if (sender is FrameworkElement e
                    && ResourceHelper.AllowAnimation
                    && ResourceHelper.SupportFluentAnimation
                    && ResourceHelper.UsePointerOverAnimations
                    && Properties.GetPointerOverAnimation(e) is string s
                    && !string.IsNullOrWhiteSpace(s))
                    CompButtonAnimate(e, s, 0, true);
            }
        }
    }

    #endregion

    #region PointerPressedAnimation

    static partial void OnPointerPressedAnimationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f)
        {
            // 1. Remove old handlers
            f.RemoveHandler(UIElement.PointerPressedEvent, (PointerEventHandler)PointerPressed);
            f.RemoveHandler(UIElement.PointerExitedEvent, (PointerEventHandler)PointerExited);

            // 2. Add new handlers
            if (e.NewValue is string s && !string.IsNullOrWhiteSpace(s))
            {
                f.AddHandler(FrameworkElement.PointerPressedEvent, new PointerEventHandler(PointerPressed), true);
                f.AddHandler(FrameworkElement.PointerExitedEvent, new PointerEventHandler(PointerExited), true);
            }

            static void PointerPressed(object sender, Windows.UI.Xaml.Input.PointerRoutedEventArgs _)
            {
                if (sender is FrameworkElement e
                    && ResourceHelper.AllowAnimation
                    && ResourceHelper.SupportFluentAnimation
                    && Properties.GetPointerPressedAnimation(e) is string s
                    && !string.IsNullOrWhiteSpace(s))
                    DoAnimate(e, s, GetClickAnimationOffset(e));
            }

            static void PointerExited(object sender, Windows.UI.Xaml.Input.PointerRoutedEventArgs _)
            {
                if (sender is FrameworkElement e
                    && ResourceHelper.AllowAnimation
                    && ResourceHelper.SupportFluentAnimation
                    && Properties.GetPointerPressedAnimation(e) is string s
                    && !string.IsNullOrWhiteSpace(s))
                    RestoreAnimate(e, s);
            }

            static void RestoreAnimate(FrameworkElement source, string key)
            {
                var parts = key.Split("|");
                if (source.GetDescendantsOfType<FrameworkElement>()
                    .FirstOrDefault(fe => fe.Name == parts[0]) is FrameworkElement target)
                {
                    double duration = 0.35;

                    if (parts.Length > 1 && parts[1] == "Scale")
                    {
                        Visual v = target.GetElementVisual();
                        v.StartAnimation(FluentAnimationHelper.CreatePointerUp(v));
                    }
                    else
                    {
                        Storyboard sb = new();
                        var ease = new BackEase { Amplitude = 0.5, EasingMode = EasingMode.EaseOut };
                        // Create translate animation
                        var t = sb.CreateTimeline<DoubleAnimationUsingKeyFrames>(target, Helpers.TargetProperty.CompositeTransform.TranslateY)
                            .AddKeyFrame(duration, 0, ease);
                        sb.Begin();

                    }
                }
            }

            static void DoAnimate(FrameworkElement source, string key, double offset)
            {
                var parts = key.Split("|");
                if (source.GetDescendantsOfType<FrameworkElement>()
                    .FirstOrDefault(fe => fe.Name == parts[0]) is FrameworkElement target)
                {

                    if (parts.Length > 1 && parts[1] == "Scale")
                    {
                        Visual v = target.GetElementVisual();
                        v.StartAnimation(FluentAnimationHelper.CreatePointerDown(v, (float)offset));
                    }
                    else
                    {
                        // Create translate animation
                        Storyboard sb = new();
                        var ease = new BackEase { Amplitude = 0.5, EasingMode = EasingMode.EaseOut };
                        sb.CreateTimeline<DoubleAnimationUsingKeyFrames>(target, Helpers.TargetProperty.CompositeTransform.TranslateY)
                            .AddKeyFrame(0.15, offset)
                            .AddKeyFrame(0.5, 0, ease);

                        sb.Begin();
                    }
                }
            }
        }
    }

    #endregion

    #region ItemContainerBackgroundTransition

    static partial void OnItemContainerBackgroundTransitionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListViewBase b)
        {
            b.ContainerContentChanging -= ContainerContentChanging;
            b.ContainerContentChanging += ContainerContentChanging;
        }

        static void ContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
        {
            if (args.ItemContainer is not null
                && GetSetContainerBackgroundTransition(args.ItemContainer) is false
                && args.ItemContainer.ContentTemplateRoot is not null)
            {
                SetSetContainerBackgroundTransition(args.ItemContainer, true);

                var c = VisualTreeHelper.GetChild(args.ItemContainer, 0);
                var b = VisualTreeHelper.GetChild(c, 0);
                if (b is Border br && br.BackgroundTransition is null)
                    br.BackgroundTransition = ResourceHelper.AllowAnimation ? GetItemContainerBackgroundTransition(sender) as BrushTransition : null;
            }
        }
    }

    #endregion

    #region Uppercase

    static partial void OnUppercaseChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBlock t && e.NewValue is string s)
            t.Text = (s ?? string.Empty).ToUpper();
    }

    #endregion

    #region DisableTranslation 

    static partial void OnDisableTranslationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Fix offset ComboBox's caused by global PerspectiveTransform3D
        if (d is Popup popup && e.NewValue is bool s && s)
        {
            popup.Opened += async (src, arg) =>
            {
                //await Task.Delay(32);
                if (src is Popup pp && pp.Child?.GetFirstDescendantOfType<Border>() is Border b)
                    b.Translation = new();
            };
        }
    }

    #endregion

    #region DisableShadow

    static partial void OnDisableShadowChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Popup popup && e.NewValue is bool s && s)
        {
            popup.Opened += async (src, arg) =>
            {
                if (src is Popup p)
                {
                    p.Shadow = null;
                    await Task.Yield();
                    p.Shadow = null;
                }
            };
        }
    }

    #endregion

    #region RenderScale

    static partial void OnRenderScaleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f && e.NewValue is double s)
        {
            var ct = f.GetCompositeTransform();
            ct.ScaleX = ct.ScaleY = s;
        }
    }

    #endregion

    #region Rotation

    static partial void OnRotationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f && f.GetElementVisual() is { } v && e.NewValue is double n)
        {
            v.CenterPoint = new(v.Size / 2f, 0f);
            v.RotationAxis = Vector3.UnitZ;
            v.RotationAngleInDegrees = (float)n;
        }
    }

    static partial void OnRotationTransitionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f
                 && f.GetElementVisual() is { } v
                 && e.NewValue is KeyTime n)
        {
            v.SetImplicitAnimation(nameof(Visual.RotationAngleInDegrees),
                v.CreateScalarKeyFrameAnimation(nameof(Visual.RotationAngleInDegrees))
                .AddKeyFrame(0, CompositionFactory.STARTING_VALUE)
                .AddKeyFrame(1, CompositionFactory.FINAL_VALUE)
                .SetDuration(n.TimeSpan));
        }
    }

    #endregion

    #region RichEditBox Text, FontStretch, FontWeight, FontStyle

    static partial void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichEditBox r)
        {
            r.TextChanged -= RichEditBox_TextChanged;
            r.TextDocument.GetText(TextGetOptions.AdjustCrlf, out string t);

            if (t.Trim() != ((string)e.NewValue).Trim())
            {
                r.TextDocument.SetText(Windows.UI.Text.TextSetOptions.None, e.NewValue as string);
                UpdateFormat(r);
            }
            
            r.TextChanged += RichEditBox_TextChanged;
        }
    }

    private static void RichEditBox_TextChanged(object sender, RoutedEventArgs e)
    {
        if (sender is RichEditBox r)
        {
            r.TextDocument.GetText(TextGetOptions.AdjustCrlf, out string t);
            SetText(r, t.TrimEnd('\r', '\n'));
        }
    }

    static partial void OnFontFamilyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichEditBox r)
            UpdateFormat(r);
    }

    static partial void OnFontStretchChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichEditBox r)
            UpdateFormat(r);
    }

    static partial void OnFontStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichEditBox r)
            UpdateFormat(r);
    }

    static partial void OnFontWeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichEditBox r)
            UpdateFormat(r);
    }

    public static Dictionary<CoreCursorType, CoreCursor> Cursors => _cursors;

    static void UpdateFormat(RichEditBox r)
    {
        FontStyle style = GetFontStyle(r);
        FontStretch stretch = GetFontStretch(r);
        FontWeight weight = GetFontWeight(r);

        ITextDocument doc = r.Document;
        doc.BatchDisplayUpdates();

        // 1. Update the document default format (for new text)
        ITextCharacterFormat defaultFormat = doc.GetDefaultCharacterFormat();
        defaultFormat.FontStretch = stretch;
        defaultFormat.Weight = weight.Weight;
        defaultFormat.FontStyle = style;
        doc.SetDefaultCharacterFormat(defaultFormat);

        // 2. Update all existing characters currently in the document
        ITextRange allText = doc.GetRange(0, TextConstants.MaxUnitCount);
        allText.CharacterFormat.FontStretch = stretch;
        allText.CharacterFormat.Weight = weight.Weight;
        allText.CharacterFormat.FontStyle = style;

        // 3. Update current cursor / selection point
        ITextCharacterFormat selFormat = doc.Selection.CharacterFormat;
        selFormat.FontStretch = stretch;
        selFormat.Weight = weight.Weight;
        selFormat.FontStyle = style;

        doc.ApplyDisplayUpdates();
    }

    #endregion

    #region ToolTip MemberPath, Template, StyleKey

    static partial void OnLazyToolTipTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
            return;

        if (e.NewValue is DataTemplate template)
        {
            ToolTip toolTip = new();
            toolTip.ContentTemplate = template;

            if (ResourceHelper.TryGet("DefaultThemeToolTipStyle", out Style style))
                toolTip.Style = style;

            toolTip.Opened += (s, args) =>
            {
                toolTip.ContentTemplate = template;
                toolTip.Content = element.DataContext;
            };

            // Release the visual tree from memory as soon as it closes
            toolTip.Closed += (s, args) => { toolTip.Content = null; };
            ToolTipService.SetToolTip(element, toolTip);
        }
        else
        {
            ToolTipService.SetToolTip(element, null);
        }
    }

    static partial void OnToolTipMemberPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListViewBase lvb)
        {
            // 1. Ensure content changes during recycling
            lvb.ContainerContentChanging -= ContainerContentChanging;
            lvb.ContainerContentChanging += ContainerContentChanging;

            // 2. Update any existing containers
            if (lvb.ItemsPanelRoot is null)
                return;
            string path = e.NewValue.ToString();
            foreach (var item in lvb.ItemsPanelRoot.Children.OfType<SelectorItem>())
                if (item.Content is not null)
                    Set(lvb, item, path);


            static void ContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
            {
                if (args.ItemContainer is null)
                    return;

                string path = GetToolTipMemberPath(sender);
                if (args.InRecycleQueue || string.IsNullOrWhiteSpace(path))
                    Set(sender, args.ItemContainer, string.Empty);
                else
                    Set(sender, args.ItemContainer, path);
            }
        }
        else if (d is SelectorItem s)
        {
            Set(null, s, e.NewValue as String);
        }
        else if (d is ContentControl c)
        {
            if (e.NewValue is string path)
            {
                Binding b = new()
                {
                    Source = c,
                    Path = new($"Content.{path}")
                };

                // Hack to support overriding tooltip style with MUXC themes
                if (ResourceHelper.TryGet("DefaultThemeToolTipStyle", out Style style))
                {
                    ToolTip t = new() { Style = style };
                    t.SetBinding(ToolTip.ContentProperty, b);
                    ToolTipService.SetToolTip(c, t);
                }
                else
                {
                    // Fast path
                    c.SetBinding(ToolTipService.ToolTipProperty, b);
                }
            }
            
        }

        static void Set(ListViewBase sender, SelectorItem item, string path = null)
        {
            if (path is null && sender is null)
            {
                item.ClearValue(ToolTipService.ToolTipProperty);
                return;
            }

            path ??= GetToolTipMemberPath(sender);

            if (string.IsNullOrWhiteSpace(path))
                item.ClearValue(ToolTipService.ToolTipProperty);
            else
            {
                Binding b = new()
                {
                    Source = item,
                    Path = new($"Content.{path}")
                };

                // Hack to support overriding tooltip style with MUXC themes
                if (ResourceHelper.TryGet("DefaultThemeToolTipStyle", out Style style))
                {
                    ToolTip t = new() { Style = style };
                    t.SetBinding(ToolTip.ContentProperty, b);
                    ToolTipService.SetToolTip(item, t);
                }
                else
                {
                    // Fast path
                    item.SetBinding(ToolTipService.ToolTipProperty, b);
                }

                if (sender is not null
                    && sender.ReadLocalValue(Properties.ToolTipPlacementProperty)
                        is PlacementMode mode) // we ignore if it is UnsetValue
                {
                    ToolTipService.SetPlacement(item, mode);
                    ToolTipService.SetPlacementTarget(item, item);
                }

            }
        }

    }

    static partial void OnToolTipPlacementChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SelectorItem si && e.NewValue is PlacementMode m)
        {
            ToolTipService.SetPlacement(si, m);
            return;
        }
        
        if (d is not Selector s
            || s.ItemsPanelRoot is not Panel panel
            || e.NewValue is not PlacementMode mode)
            return;

        foreach (var item in panel.GetFirstLevelDescendantsOfType<SelectorItem>())
            ToolTipService.SetPlacement(item, mode);
    }

    // Provides template-able ToolTips for ListViewItems
    static partial void OnToolTipTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListViewBase lvb)
        {
            // 1. Ensure content changes during recycling
            lvb.ContainerContentChanging -= ContainerContentChanging;
            lvb.ContainerContentChanging += ContainerContentChanging;

            // 2. Update any existing containers
            if (lvb.ItemsPanelRoot is null)
                return;

            foreach (var item in lvb.ItemsPanelRoot.Children.OfType<SelectorItem>())
            {
                var tooltip = ToolTipService.GetToolTip(item) as ToolTip;
                if (e.NewValue is null)
                {
                    // Remove tool tip
                    if (tooltip is not null)
                        tooltip.Opened -= OnToolTipOpened;

                    ToolTipService.SetToolTip(item, null);
                }
                else
                {
                    // Ensure there is a tooltip
                    if (tooltip is null)
                        tooltip = Create(item, lvb);
                    tooltip.Placement = GetToolTipPlacement(lvb);
                }
            }

            static void ContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
            {
                if (args.ItemContainer is null)
                    return;

                if (args.InRecycleQueue)
                {
                    if (ToolTipService.GetToolTip(args.ItemContainer) is ToolTip rtt)
                        rtt.Opened -= OnToolTipOpened;
                }
                else
                    Create(args.ItemContainer, sender);
            }

            static ToolTip Create(SelectorItem item, ListViewBase sender)
            {
                // TabViewItem's create their own blank ToolTip, so we specifically 
                // want to override that default empty ToolTip so we can show our own.
                bool tabViewHack = sender is TabViewListView;

                if (ToolTipService.GetToolTip(item) is not ToolTip t
                    // Default TabViewItem TT is disabled and empty
                    || (tabViewHack && t.IsEnabled is false && t.Content is null))
                {
                    t = new() { Tag = sender };

                    if (ResourceHelper.TryGet("DefaultThemeToolTipStyle", out Style style))
                        t.Style = style;

                    t.Tag = sender;

                    t.Placement = GetToolTipPlacement(sender);
                    ToolTipService.SetToolTip(item, t);
                }

                t.Opened -= OnToolTipOpened;
                t.Opened += OnToolTipOpened;

                SetTag(t, item);

                return t;
            }

            static void OnToolTipOpened(object sender, RoutedEventArgs e)
            {
                if (sender is ToolTip t
                    && t.Tag is ListViewBase lb
                    && GetTag(t) is SelectorItem item
                    && GetToolTipTemplate(lb) is DataTemplate template)
                {
                    var content = (FrameworkElement)template.LoadContent();
                    content.DataContext = item.DataContext ?? item.Content;
                    t.Content = content;
                }
            }
        }
    }

    static async partial void OnToolTipStyleKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // MUXC styles don't allow overriding default tooltip style in XAML
        // so we use this code to force
        if (e.NewValue is string key && !string.IsNullOrWhiteSpace(key)
            && ResourceHelper.TryGet(key, out Style style))
        {
            if (d is ToolTip st)
            {
                st.Style = style;
                return;
            }

            var temp = ToolTipService.GetToolTip(d);
            if (temp is null) // Bad little hack to allow x:UID setters (or equivalent) to run
                await Task.Yield();

            if (ToolTipService.GetToolTip(d) is { } tt)
            {
                if (tt is ToolTip t)
                    t.Style = style;
                else
                {
                    // Most of our tooltips will be strings set automatically
                    // by x:UID, so we need to create a shell ToolTip around
                    // them to place the style on.
                    ToolTipService.SetToolTip(d, null);
                    t = new ToolTip();
                    t.Content = tt;
                    t.Placement = ToolTipService.GetPlacement(d);
                    t.Style = style;

                    ToolTipService.SetToolTip(d, t);
                }
            }
        }
    }

    static partial void OnToolTipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Workaround an MUXC bug that does not allow overriding ToolTip style in XAML
        if (ResourceHelper.TryGet("DefaultThemeToolTipStyle", out Style style))
        {
            if (ToolTipService.GetToolTip(d) is not ToolTip t)
            {
                t = new();
                ToolTipService.SetToolTip(d, null);
            }

            t.Style = style;
            t.Content = e.NewValue;

            ToolTipService.SetToolTip(d, t);
        }
        else
        {
            // Fast path
            ToolTipService.SetToolTip(d, e.NewValue);
        }
    }

    #endregion

    #region GridDefinitions

    static partial void OnGridDefinitionsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f && e.NewValue is string s)
        {
            char c = s.Contains(",") ? ',' : ' ';
            string[] parts = s.Split(c, StringSplitOptions.RemoveEmptyEntries);

            Grid g = f as Grid;
            g?.RowDefinitions?.Clear();
            g?.ColumnDefinitions?.Clear();

            foreach (var part in parts)
            {
                if (g is not null)
                {
                    // Create Grid Column or Row definitions

                    if (part.StartsWith("cs"))
                    {
                        g.ColumnSpacing = Convert.ToDouble(part.Remove(0, 2));
                    }
                    else if (part.StartsWith("rs"))
                    {
                        g.RowSpacing = Convert.ToDouble(part.Remove(0, 2));
                    }
                    else if (part.StartsWith('c'))
                    {
                        var p = part.Remove(0, 1);
                        ColumnDefinition cd = new();
                        if (p == "*")
                            cd.Width = new(1, GridUnitType.Star);
                        else if (p.EndsWith("*"))
                            cd.Width = new(Convert.ToDouble(p.Remove(p.Length - 1)), GridUnitType.Star);
                        else if (p == "Auto")
                            cd.Width = GridLength.Auto;
                        else if (!string.IsNullOrEmpty(p))
                            cd.Width = new(Convert.ToDouble(p));

                        g.ColumnDefinitions.Add(cd);
                    }
                    else if (part.StartsWith('r'))
                    {
                        var p = part.Remove(0, 1);
                        RowDefinition cd = new();
                        if (p == "*")
                            cd.Height = new(1, GridUnitType.Star);
                        else if (p.EndsWith("*"))
                            cd.Height = new(Convert.ToDouble(p.Remove(p.Length - 1)), GridUnitType.Star);
                        else if (p == "Auto")
                            cd.Height = GridLength.Auto;
                        else if (!string.IsNullOrEmpty(p))
                            cd.Height = new(Convert.ToDouble(p));

                        g.RowDefinitions.Add(cd);
                    }
                }
                else
                {
                    // Set Column or Row attached properties
                    if (part.StartsWith('c'))
                    {
                        string p = part.Remove(0, 1);
                        Grid.SetColumn(f, Convert.ToInt32(p));
                    }
                    else if (part.StartsWith('r'))
                    {
                        string p = part.Remove(0, 1);
                        Grid.SetRow(f, Convert.ToInt32(p));
                    }
                    if (part.StartsWith("cs"))
                    {
                        string p = part.Remove(0, 2);
                        Grid.SetColumnSpan(f, Convert.ToInt32(p));
                    }
                    else if (part.StartsWith("rs"))
                    {
                        string p = part.Remove(0, 2);
                        Grid.SetRowSpan(f, Convert.ToInt32(p));
                    }
                }
            }

            f.InvalidateArrange();
        }
    }

    #endregion

    #region Hyperlink

    static partial void OnHyperlinkChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ButtonBase b)
        {
            b.Click -= B_Click;
            b.Click += B_Click;

            static void B_Click(object sender, RoutedEventArgs e)
            {
                var link = GetHyperlink((DependencyObject)sender);
                if (!string.IsNullOrWhiteSpace(link)
                    && Uri.TryCreate(link, UriKind.RelativeOrAbsolute, out Uri uri))
                    _ = Launcher.LaunchUriAsync(uri);
            }
        }
    }

    #endregion

    #region Cursor

    private static readonly object _cursorLock = new();
    private static readonly CoreCursor _defaultCursor = new(CoreCursorType.Arrow, 1);
    private static readonly Dictionary<CoreCursorType, CoreCursor> _cursors = new() { { CoreCursorType.Arrow, _defaultCursor } };

    static partial void OnCursorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
            return;

        var value = (CoreCursorType)e.NewValue;

        // lock ensures CoreCursor creation and event handlers attachment/detachment is atomic
        lock (_cursorLock)
        {
            if (!Cursors.ContainsKey(value))
                Cursors[value] = new CoreCursor(value, 1);

            // make sure event handlers are not attached twice to element
            element.PointerEntered -= Element_PointerEntered;
            element.PointerEntered += Element_PointerEntered;
            element.PointerExited -= Element_PointerExited;
            element.PointerExited += Element_PointerExited;
            element.Unloaded -= ElementOnUnloaded;
            element.Unloaded += ElementOnUnloaded;
        }

        static void Element_PointerEntered(object sender, PointerRoutedEventArgs e)
        {
            CoreCursorType cursor = GetCursor((FrameworkElement)sender);
            ViewService.Current.PointerCursor = Cursors[cursor];
        }

        static void Element_PointerExited(object sender, PointerRoutedEventArgs e)
        {
            // when exiting change the cursor to the target Mouse.Cursor value of the new element
            CoreCursor cursor;
            if (e.OriginalSource is FrameworkElement newElement)
                cursor = Cursors[GetCursor(newElement)];
            else
                cursor = _defaultCursor;

            ViewService.Current?.PointerCursor = cursor;
        }

        static void ElementOnUnloaded(object sender, RoutedEventArgs routedEventArgs)
        {
            // when the element is programatically unloaded, reset the cursor back to default
            // this is necessary when click triggers immediate change in layout and PointerExited is not called
            ViewService.Current?.PointerCursor = _defaultCursor;
        }
    }

    #endregion

    #region Shadow

    static partial void OnReceiverChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ThemeShadow s && e.NewValue is FrameworkElement f)
            s.Receivers.Add(f);
    }

    static partial void OnDepthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f && e.NewValue is double v)
            f.Translation = new Vector3(0, 0, (float)v);
    }

    #endregion

    #region SetPreviewString

    static partial void OnPreviewStringTriggerChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f && f is TextBlock or DirectText)
        {
            // Get the default preview string
            string text = ResourceHelper.AppSettings.GetFamilyPreviewString();

            //var l = t.GetFirstAncestorOfType<PreviewTip>();
            //var v = GetTag(l);

            // If we have an active "char" search we want to show this characters in the ToolTip instead
            if (f.GetFirstAncestorOfType<PreviewTip>() is { } pt
                && GetTag(pt) is MainViewModel vm
                && vm.FontSearch is { Length: > 4 } query
                && FontFinder.IsQuery(query, Localization.Get("CharacterFilter"), "char:", out string q))
                text = q;

            // Try use fonts default preview string if we're not providing one.
            // Useful for Segoe UI emoji / other symbol fonts with specific
            // preview strings that would show nothing by default
            else if (e.NewValue is CMFontFace variant)
                text = variant.TryGetSampleText() ?? text;

            f.SetTextString(text);
        }
    }

    #endregion

    #region IsContainerEnabled

    static partial void OnIsContainerEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f && e.NewValue is bool b)
        {
            if (f.IsLoaded)
            {
                if (f.GetFirstAncestorOfType<UXComboBoxItem>() is { } item)
                    item.IsEnabled = b;
            }
            else
            {
                f.Loaded -= OnLoaded;
                f.Loaded += OnLoaded;
            }


            static void OnLoaded(object sender, RoutedEventArgs e)
            {
                FrameworkElement s = (FrameworkElement)sender;
                s.Loaded -= OnLoaded;

                if (s.GetFirstAncestorOfType<UXComboBoxItem>() is { } item)
                    item.IsEnabled = GetIsContainerEnabled(s);
            }
        }
    }

    #endregion

    #region MaterialCornerStyle

    static partial void OnMaterialCornerStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f && e.NewValue is not null && (MaterialCornerStyle)e.NewValue is MaterialCornerStyle mode)
        {
            f.SizeChanged -= OnSizeChanged;

           if (mode is not MaterialCornerStyle.None)
            {
                // .Small is fixed size and doesn't care about element size
                if (mode is not MaterialCornerStyle.Small)
                    f.SizeChanged += OnSizeChanged;

                UpdateMaterialCornerRadius(f, mode);
            }
            else if (
                e.OldValue is MaterialCornerStyle o
                && o != MaterialCornerStyle.None)
            {
                UpdateMaterialCornerRadius(f, mode);
            }
        }

        static void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (sender is FrameworkElement f && GetMaterialCornerStyle(f) is MaterialCornerStyle mode)
                UpdateMaterialCornerRadius(f, mode);
        }
    }

    static void UpdateMaterialCornerRadius(FrameworkElement f, MaterialCornerStyle mode)
    {
        if (f.ActualHeight <= 0)
            return;

        double max = mode == MaterialCornerStyle.Default ? 16 : 10000;
        double height = Math.Min(max, f.ActualHeight / 2d);

        CornerRadius radius = mode switch
        {
            MaterialCornerStyle.None => new(),
            MaterialCornerStyle.Small => new (4),
            MaterialCornerStyle.FlatLeft => new (0, height, height, 0),
            MaterialCornerStyle.FlatRight => new (height,0, 0, height),
            _ => new CornerRadius(height)
        };
            
        if (f is Control c)
            c.CornerRadius = radius;
        else if (f is ContentPresenter p)
            p.CornerRadius = radius;
        else if (f is Grid g)
            g.CornerRadius = radius;
        else if (f is Border b)
            b.CornerRadius = radius;
        else if (f is StackPanel s)
            s.CornerRadius = radius;
        else if (f is RelativePanel r)
            r.CornerRadius = radius;
    }

    #endregion

    #region ThemeIcon

    static partial void OnThemeIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is ThemeIcon i)
        {
            if (d is FontIcon f)
                ThemeIconGlyph.Make(i, f);
            else if(d is BitmapIcon bmp)
                ThemeIconGlyph.MakeBitmap(i, bmp);
            else if (d is AppBarToggleButton atb)
                atb.Icon = ThemeIconGlyph.Make(i);
            else if (d is AppBarButton abb)
                abb.Icon = ThemeIconGlyph.Make(i);
            else if (d is MenuButton mb)
                mb.Icon = ThemeIconGlyph.Make(i);
            else if (d is MenuFlyoutItem mfi)
                mfi.Icon = ThemeIconGlyph.Make(i);
            else if (d is MenuFlyoutSubItem mfsi)
                mfsi.Icon = ThemeIconGlyph.Make(i);
        }

        
    }

    #endregion

    #region ZoomHelper

    static partial void OnZoomHelperChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement element)
        {
            if (e.OldValue is ZoomHelper oldHelper)
                oldHelper.Detach(element);

            if (e.NewValue is ZoomHelper newHelper)
                newHelper.Attach(element);
        }
    }

    #endregion

    #region UseZoomHelper

    static partial void OnUseZoomHelperChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement element && e.NewValue is bool b)
        {
            if (b)
            {
                ZoomHelper helper = new() { TriggerWhenFocused = true };
                SetZoomHelper(element, helper);

                if (element is RadioButtons || element is Windows.UI.Xaml.Controls.Primitives.Selector)
                {
                    helper.ZoomInRequested += ZoomIn;
                    helper.ZoomOutRequested += ZoomOut;
                }

                if (element is Slider)
                {
                    helper.Mode = ZoomTriggerMode.Delta;
                    helper.ZoomRequested += Zoom;
                }
            }
            else
            {
                if (GetZoomHelper(element) is ZoomHelper old)
                {
                    old.ZoomInRequested -= ZoomIn;
                    old.ZoomOutRequested -= ZoomOut;
                    old.ZoomRequested -= Zoom;
                }

                SetZoomHelper(element, null);
            }

            static void ZoomIn(object sender, EventArgs e)
            {
                if (sender is not ZoomHelper z)
                    return;

                if (z.Target is RadioButtons r
                    && r.SelectedIndex < r.ItemsCount() - 1)
                    r.SelectedIndex++;
                else if (z.Target is Windows.UI.Xaml.Controls.Primitives.Selector s
                    && s.SelectedIndex < s.ItemsCount() - 1)
                    s.SelectedIndex++;
            }
            static void ZoomOut(object sender, EventArgs e)
            {
                if (sender is not ZoomHelper z)
                    return;

                if (z.Target is RadioButtons r
                    && r.SelectedIndex > 0)
                    r.SelectedIndex--;
                else if (z.Target is Windows.UI.Xaml.Controls.Primitives.Selector s
                    && s.SelectedIndex > 0)
                    s.SelectedIndex--;
            }

            static void Zoom(object sender, double e)
            {
                if (sender is not ZoomHelper z)
                    return;

                if (z.Target is Slider s)
                    s.Value += e > 0 ? s.LargeChange : -s.LargeChange;
            }
        }
    }

    #endregion

    #region BackgroundTransition

    static partial void OnBackgroundTransitionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Border b)
            b.BackgroundTransition = e.NewValue as BrushTransition;
        else if (d is ContentPresenter cp)
            cp.BackgroundTransition = e.NewValue as BrushTransition;
        else if (d is Panel p)
            p.BackgroundTransition = e.NewValue as BrushTransition;
    }


    #endregion

    #region ItemClickCommand

    static partial void OnItemClickCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListViewBase lvb)
        {
            lvb.ItemClick -= ItemClick;
            lvb.ItemClick += ItemClick;
        }

        static void ItemClick(object sender, ItemClickEventArgs e)
        {
            if (GetItemClickCommand((DependencyObject)sender) is ICommand command
                && command.CanExecute(e.ClickedItem))
                command.Execute(e.ClickedItem);
        }
    }

    #endregion

    #region CompositeTransform

    static partial void OnCompositeTransformChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f && e.NewValue is bool b && b)
            f.GetCompositeTransform();
    }

    #endregion

    #region Target/Value

    #region Target

    static partial void OnTargetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Timeline t)
        {
            if (e.NewValue is string s && s.Contains("."))
            {
                var i = s.IndexOf(".");
                var name = s[..i];
                var prop = s.Remove(0, i + 1);
                Storyboard.SetTargetName(t, name);

                if (prop.StartsWith("CompositeTransform."))
                    prop = $"(UIElement.RenderTransform).({prop})";
                else if (prop =="TranslateX")
                    prop = "(UIElement.RenderTransform).(CompositeTransform.TranslateX)";
                else if (prop == "TranslateY")
                    prop = "(UIElement.RenderTransform).(CompositeTransform.TranslateY)";
                else if (prop == "ScaleX")
                    prop = "(UIElement.RenderTransform).(CompositeTransform.ScaleX)";
                else if (prop == "ScaleY")
                    prop = "(UIElement.RenderTransform).(CompositeTransform.ScaleY)";
                else if (prop == "Rotation")
                    prop = "(UIElement.RenderTransform).(CompositeTransform.Rotation)";

                Storyboard.SetTargetProperty(t, prop);
            }
            else
                Storyboard.SetTarget(t, e.NewValue as DependencyObject);
        }
    }

    static partial void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ObjectAnimationUsingKeyFrames ani)
        {
            //ani.KeyFrames.Clear();
            ani.AddKeyFrame(0, e.NewValue);
        }
        else if (d is DoubleAnimationUsingKeyFrames da && e.NewValue is double v)
        {
            //da.KeyFrames.Clear();
            da.AddKeyFrame(0, v);
        }
    }

    #endregion

    #endregion

    #region CreateReversed

    static partial void OnCreateReversedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is VisualTransition t && e.NewValue is VisualStateGroup group)
        {
            group.Transitions.Add(new VisualTransition()
            {
                Storyboard = t.Storyboard.CreateReversed(),
                From = t.To,
                To = t.From
            });
        }
    }

    #endregion

    #region SetStandardFadeInOut

    static partial void OnEnableStandardFadeInOutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f)
            CompositionFactory.SetStandardFadeInOut(f, null);
    }

    static partial void OnEnableAutoScaleAnimationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f)
        {
            f.SizeChanged -= Container_SizeChanged;

            if (e.NewValue is bool b && b)
                f.SizeChanged += Container_SizeChanged;
        }

        static void Container_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (ResourceHelper.AllowAnimation is false)
                return;

            // 0. Don't animate on initial layout/zero sizes
            if (e.PreviousSize.Width <= 0 || e.PreviousSize.Height <= 0 ||
                e.NewSize.Width <= 0 || e.NewSize.Height <= 0)
                return;
            var visual = ((FrameworkElement)sender).GetElementVisual();
            var compositor = visual.Compositor;

            // 1. Calculate the starting scale factor relative to the new final size
            float startScaleX = (float)(e.PreviousSize.Width / e.NewSize.Width);
            float startScaleY = (float)(e.PreviousSize.Height / e.NewSize.Height);
            var startScale = new Vector3(startScaleX, startScaleY, 1f);
            visual.Properties.InsertVector3("StartScale", startScale);

            // 2. Configure the Scale animation
            //    Ensure the scale animation scales from the center of the element
            //visual.CenterPoint = new Vector3(
            //    (float)(e.NewSize.Width / 2),
            //    (float)(e.NewSize.Height / 2),
            //    0f);
            //visual.CenterPoint = Vector3.Zero;

            // 3. Get a cache scale animation to play
            Vector3KeyFrameAnimation _scaleAni = visual.GetCached("__Aut0ScAlE", () =>
            {
                return ViewService.Current.Compositor.CreateVector3KeyFrameAnimation()
                    .SetTarget(nameof(Visual.Scale))
                    .AddKeyFrame(0, "Props.StartScale")
                    .AddScaleKeyFrame(1, 1)
                    .SetDuration(0.4);
            });

            // 5. Start the animation with this element's property set
            visual.StartAnimation(_scaleAni.SetParameter("Props", visual.Properties));
        }
    }

    #endregion

    #region FontUri

    static partial void OnFontUriChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Glyphs g)
        {
            if (e.NewValue is Uri u)
                g.FontUri = u;
            else
                g.ClearValue(Properties.FontUriProperty);
        }
    }

    #endregion

    #region CloseOnInvoke

    static partial void OnCloseOnInvokeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement f)
        {
            if (f is Button b)
            {
                b.Click -= B_Click;
                if (e.NewValue is bool val && val)
                    b.Click += B_Click;
            }
        }

        static void B_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement f 
                && f.GetFirstAncestorOfType<FlyoutPresenter>() 
                    is FlyoutPresenter { Content: FrameworkElement content}
                && Properties.GetTag(content) is Flyout flyout)
                flyout.Hide();
        }
    }

    #endregion
}
