using CharacterMap.Views;
using CommunityToolkit.Mvvm.Input;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.ApplicationModel.Core;
using Windows.System;
using Windows.UI.Xaml;

namespace CharacterMap.ViewModels;

public enum FontDisplayMode
{
    CharacterMapState = 0,
    GlyphMapState = 1,
    LigaturesState = 2,
    OpenTypeState = 3,
    TypeRampState = 4
}

public partial class RampOption : ObservableObject
{
    public int FontSize { get; set; } = 12;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UseNativeRender))]
    CharacterRenderingOptions _option;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UseNativeRender))]
    bool _showGlyphBounds;

    public bool UseNativeRender => Option?.RequiresNativeRender == true || ShowGlyphBounds;
}


public partial class FontMapViewModel : ViewModelBase
{
    #region Properties

    private bool _blockChar = false;
    private bool _isCharTypographyOverridden = false;
    private bool _isSyncingTypography = false;
    private CMFontFamily _lastTypographyFamily = null;

    protected override bool TrackAnimation => true;

    private NativeInterop _interop { get; }

    private Debouncer _searchDebouncer { get; }

    private ConcurrencyToken.ConcurrencyTokenGenerator _searchTokenFactory { get; }

    private int[] _rampSizes { get; } = [ 12, 18, 24, 48, 72, 96, 110, 134 ];

    public StorageFile SourceFile { get => Get<StorageFile>(); set { if (Set(value)) { OnPropertyChanged(nameof(IsInstallable)); } } }

    public ExportStyle BlackColor { get; } = ExportStyle.Black;
    public ExportStyle WhiteColor { get; } = ExportStyle.White;
    public ExportStyle GlyphColor { get; } = ExportStyle.ColorGlyph;

    public IDialogService DialogService { get; }
    public RelayCommand<ExportParameters> CommandSaveSvg { get; }
    public DWriteFallbackFont FallbackFont => FontFinder.Fallback; // Do *not* use { get;} here
    public bool IsExternalFile { get; set; }
    internal bool IsLoadingCharacters { get; private set; }

    public TypographyVariation SelectedTypography { get => GetV(TypographyVariation.None); set => Set(value ?? TypographyVariation.None); }
    public TypographyFeatureInfo SelectedCharTypography { get => GetV(TypographyFeatureInfo.None); set => Set(value ?? TypographyFeatureInfo.None); }
    public List<UnicodeRangeModel> SelectedGlyphCategories { get => Get<List<UnicodeRangeModel>>(); private set => Set(value); }
    public List<RampOption> Ramps { get; }

    public FontMapSearchModel Search { get; } = new();

    [ObservableProperty] CharacterRenderingOptions _renderingOptions;
    [ObservableProperty] TypographyFeatureSet _typographySet = TypographyFeatureSet.Empty;
    [ObservableProperty] DWriteTypographyCollection _activeTypographyCollection = new();
    [ObservableProperty] DWriteTypographyCollection _selectedCharTypographyCollection = new();

    public bool HasTypographyOptions => TypographySet?.HasFeatures == true;
    public bool HasActiveTypographyCustomizations => TypographySet?.HasCustomizations == true;

    [ObservableProperty] IReadOnlyList<Character> _chars;
    [ObservableProperty] IReadOnlyList<DevProviderBase> _providers;
    [ObservableProperty] IReadOnlyList<TypographyVariation> _typographyFeatures;
    [ObservableProperty] GroupedCharacterSource _groupedChars;

    [ObservableProperty] bool _showColorGlyphs = true;
    [ObservableProperty] bool _importButtonEnabled = true;
    [ObservableProperty] bool _showingUnihan = true;
    [ObservableProperty] bool _isLoading;
    [ObservableProperty] bool _isSequenceRootVisible;
    [ObservableProperty] bool _isFiltered;
    [ObservableProperty] string _titlePrefix;
    [ObservableProperty] string _xamlPath;
    [ObservableProperty] string _sequence = string.Empty;
    [ObservableProperty] FontItem _selectedFont;
    [ObservableProperty] FolderContents _folder;
    [ObservableProperty] DevProviderBase _selectedProvider;
    [ObservableProperty] FaceAnalysisModel _selectedFaceAnalysis;
    public FontDisplayMode DisplayMode { get => Get<FontDisplayMode>(); set { if (Set(value)) { UpdateTypography(); } } }

    public bool IsInstallable =>
        IsExternalFile
        && SourceFile is not null
        && SourceFile.FileType.ToLower() is ".woff" or ".woff2";

    partial void OnShowColorGlyphsChanged(bool value)
    {
        if (RenderingOptions is not null)
            RenderingOptions = RenderingOptions with { ColorRenderOption = value ? DWriteColorRenderOption.Default : DWriteColorRenderOption.Monochrome };
        if (DisplayMode == FontDisplayMode.TypeRampState)
            UpdateRampOptions();
    }

    partial void OnSelectedFontChanging(FontItem value)
    {
        // Remove property changed listener from old font
        if (SelectedFont is not null)
            SelectedFont.PropertyChanged -= SelectedFont_PropertyChanged;
    }

    partial void OnSelectedFontChanged(FontItem value)
    {
        TitleBarHelper.SetTitle(value?.Font?.Name);

        if (SelectedFont is not null)
        {
            // Add property changed listener to new font
            SelectedFont.PropertyChanged -= SelectedFont_PropertyChanged;
            SelectedFont.PropertyChanged += SelectedFont_PropertyChanged;

            TitlePrefix = value.Font.Name + " -";
            SelectedFace = value.Selected;

            if (Set(SelectedFont.DisplayMode, nameof(DisplayMode)))
                UpdateTypography();
        }
        else
            SelectedFace = null;
    }

    public CMFontFace SelectedFace
    {
        get => field;
        set
        {
            if (value != field)
            {
                Chars = null;
                field = value;
                int idx = Settings.LastSelectedCharIndex;
                LoadVariant(value);
                OnPropertyChanged();
                UpdateTypography();
                SetDefaultChar(idx);
                UpdateDevValues();
                
                if (value is not null)
                {
                    SelectedFont.Selected = value;
                    RenderingOptions = RenderingOptions with
                    {
                        ActiveFontFace = SelectedFaceAnalysis.ActiveFace
                    };
                }
            }
        }
    }

    public CharacterAnalysisModel SelectedChar
    {
        get => field;
        set
        {
            if (field == value || _blockChar) return;
            field = value;
            if (value is { Char: not null })
                Settings.LastSelectedCharIndex = (int)value.Char.UnicodeIndex;
            _isCharTypographyOverridden = false;
            SelectedCharTypographyCollection = ActiveTypographyCollection;
            OnPropertyChanged();
            UpdateDevValues();
        }
    }

    public string TypeRampText
    {
        get => field;
        set
        {
            if (value != null && value.Length > 100)
                value = value.Substring(0, 100);

            Set(ref field, value);
        }
    }

    #endregion




    public FontMapViewModel(IDialogService dialogService)
    {
        DialogService = dialogService;
        SelectedGlyphCategories = Unicode.CreateRangesList();

        Ramps = _rampSizes.Select(r => new RampOption { FontSize = r }).ToList();

        if (DesignMode.DesignModeEnabled is false)
            _interop = Utils.GetInterop();

        _searchDebouncer = new Debouncer();
        _searchTokenFactory = new ConcurrencyToken.ConcurrencyTokenGenerator();
        Register<RampOptionsUpdatedMessage>(m => UpdateTextOptions());
    }

    public void Activated()
    {
        if (TypographySet is not null)
        {
            TypographySet.Changed -= TypographySet_Changed;
            TypographySet.Changed += TypographySet_Changed;
        }

        Messenger.Unregister<RampOptionsUpdatedMessage>(this);
        Register<RampOptionsUpdatedMessage>(m => UpdateTextOptions());
    }

    public void Deactivated()
    {
        if (TypographySet is not null)
            TypographySet.Changed -= TypographySet_Changed;
        Messenger.UnregisterAll(this);
    }

    protected override void OnPropertyChangeNotified(string propertyName)
    {
        switch (propertyName)
        {
            case nameof(SelectedTypography):
                if (!_isSyncingTypography)
                {
                    if (SelectedTypography.IsNone)
                        TypographySet?.Reset();
                    else
                        TypographySet?.ApplyFrom([SelectedTypography.Feature]);
                }
                break;
            case nameof(SelectedCharTypography):
                if (!_isSyncingTypography)
                {
                    SelectedChar?.UpdateAnalysis(SelectedCharTypographyCollection);
                    UpdateDevValues();
                }
                break;
            case nameof(DisplayMode) when SelectedFont is not null:
                SelectedFont.DisplayMode = DisplayMode;
                break;
        }
    }

    private void UpdateTextOptions() => OnSyncContext(() => { SelectedFaceAnalysis?.UpdateRampOptions(); });

    private void SelectedFont_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (sender is FontItem item)
        {
            if (e.PropertyName == nameof(FontItem.Selected))
                SelectedFace = item.Selected;
        }
    }

    public void UpdateCategories(IList<UnicodeRangeModel> value)
    {
        SelectedGlyphCategories = value.ToList();
        Search.SetContext(SelectedFaceAnalysis, SelectedGlyphCategories);
        UpdateCharacters();
    }

    private void UpdateCharacters()
    {
        int last = Settings.LastSelectedCharIndex;
        _blockChar = true;
        if (!SelectedGlyphCategories.Any(c => !c.IsSelected))
        {
            // Fast path : all characters;
            Chars = SelectedFace?.GetCharacters();
            GroupedChars = UnicodeRangeGroup.CreateGroups(SelectedFace);
            IsFiltered = false;
        }
        else
        {
            // Filter characters
            var items = Unicode.FilterCharacters(SelectedFace?.GetCharacters(), SelectedGlyphCategories, false);

            // Only change the character source if we actually need too
            if (Chars is null || items.Count != Chars.Count)
            {
                Chars = items;
                GroupedChars = GroupedCharacterSource.Create(items, SelectedFaceAnalysis.IsMDL2Font);
            }
            else
            {
                for (int i = 0; i < items.Count; i++)
                    if (items[i] != Chars[i])
                    {
                        Chars = items;
                        GroupedChars = GroupedCharacterSource.Create(items, SelectedFaceAnalysis.IsMDL2Font);
                        break;
                    }
            }

            IsFiltered = true;
        }

        SetDefaultChar(last);
    }

    private void LoadVariant(CMFontFace variant, bool allowRetry = true)
    {
        try
        {
            IsLoadingCharacters = true;

            // 1. Update categories
            SelectedGlyphCategories = Unicode.GetCategories(SelectedFace, FontFinder.IsMDL2(SelectedFace));

            // 2. Load variant data
            if (variant != null)
            {
                SelectedFaceAnalysis = new(SelectedFace);
                ShowColorGlyphs = SelectedFaceAnalysis.ShowColorGlyphs;
            }
            else
            {
                SelectedFaceAnalysis = new (null);
                ShowColorGlyphs = false;
                ImportButtonEnabled = false;
            }

            // 3. Update characters
            UpdateCharacters();

            Search.Clear();
            Search.SetContext(SelectedFaceAnalysis, SelectedGlyphCategories);
            Search.DebounceSearch(Search.Query, 100);

            IsLoadingCharacters = false;
        }
        catch
        {
            /* 
             * Hack to avoid crash.
             * When launching the app by double clicking on a font file when the app is closed,
             * creating a CanvasTextLayout can fail for some unknown reason. So we retry it.
             * If we get caught in a never ending loop here, something horrible has occurred.
             */
            IsLoadingCharacters = false;

            if (allowRetry)
                ViewService.Current.Enqueue(async () =>
                {
                    await Task.Delay(100);
                    if (variant == SelectedFace)
                        LoadVariant(variant, false);
                });
        }
    }
 
    internal void UpdateVariations()
    {
        SelectedFaceAnalysis?.UpdateVariations();
        SelectedChar?.UpdateAnalysis(SelectedCharTypographyCollection);

        if (SelectedFace is not null && SelectedChar is not null)
            UpdateDevValues();
        else if (RenderingOptions is not null && SelectedFaceAnalysis is not null)
        {
            RenderingOptions = RenderingOptions with
            {
                Axis = SelectedFaceAnalysis.VariationAxis,
                ActiveFontFace = SelectedFaceAnalysis.ActiveFace
            };
            UpdateRampOptions();
        }
        else
            UpdateRampOptions();
    }

    private void TypographySet_Changed(object sender, EventArgs e)
    {
        SyncFromTypographySet();
    }

    private void SyncFromTypographySet()
    {
        _isSyncingTypography = true;
        try
        {
            _isCharTypographyOverridden = false;
            DWriteTypographyCollection col = TypographySet?.ToDWriteCollection() ?? new();
            ActiveTypographyCollection = col;
            SelectedCharTypographyCollection = col;

            List<TypographyFeatureInfo> effective = GetEffectiveFeatureInfos();
            TypographyFeatureInfo primary = effective.FirstOrDefault(f => f is not null && f.Feature != DWriteTypographyFeatureName.None)
                ?? TypographyFeatureInfo.None;
            TypographyVariation matched = TypographyFeatures?.FirstOrDefault(t => t.Feature == primary)
                ?? (primary.Feature == DWriteTypographyFeatureName.None ? TypographyVariation.None : new(primary));

            SelectedTypography = matched;
            SelectedCharTypography = primary;
            OnPropertyChanged(nameof(HasActiveTypographyCustomizations));
            OnPropertyChanged(nameof(SelectedTypography));
        }
        finally
        {
            _isSyncingTypography = false;
        }

        SelectedChar?.UpdateAnalysis(SelectedCharTypographyCollection);
        UpdateDevValues();
    }

    public void SetPreviewTypographyOverride(TypographyVariation tv)
    {
        _isSyncingTypography = true;
        try
        {
            if (tv is null || tv.IsNone)
            {
                if (TypographySet?.HasCustomizations == true)
                {
                    _isCharTypographyOverridden = true;
                    SelectedCharTypographyCollection = new();
                }
                else
                {
                    _isCharTypographyOverridden = false;
                    SelectedCharTypographyCollection = ActiveTypographyCollection;
                }
                SelectedCharTypography = TypographyFeatureInfo.None;
            }
            else
            {
                _isCharTypographyOverridden = true;
                SelectedCharTypography = tv.Feature;
                SelectedCharTypographyCollection = new(tv.Feature.Feature, tv.Feature.Parameter);
            }
        }
        finally
        {
            _isSyncingTypography = false;
        }

        SelectedChar?.UpdateAnalysis(SelectedCharTypographyCollection);
        UpdateDevValues();
    }

    public List<TypographyFeatureInfo> GetEffectiveFeatureInfos()
        => TypographySet?.ToFeatureInfoList() ?? [TypographyFeatureInfo.None];

    public List<TypographyFeatureInfo> GetEffectiveCharFeatureInfos()
        => _isCharTypographyOverridden ? [SelectedCharTypography] : GetEffectiveFeatureInfos();

    private void UpdateTypography()
    {
        TypographyFeatureSet previous = TypographySet;
        bool sameFamily = SelectedFont?.Font is not null && ReferenceEquals(_lastTypographyFamily, SelectedFont.Font);
        _lastTypographyFamily = SelectedFont?.Font;

        if (previous is not null)
            previous.Changed -= TypographySet_Changed;

        if (SelectedFace == null)
        {
            TypographyFeatures = [];
            TypographySet = TypographyFeatureSet.Empty;
        }
        else
        {
            bool singleGlyphOnly = DisplayMode != FontDisplayMode.TypeRampState;
            TypographyFeatures = (singleGlyphOnly ? SelectedFace.XamlTypographyFeatures : SelectedFace.TypographyFeatures)
                .Select(f => new TypographyVariation(f))
                .ToList();

            TypographyFeatureSet next = TypographyFeatureSet.Create(SelectedFace, singleGlyphOnly);
            if (sameFamily && previous is { HasCustomizations: true })
                next.ApplyFrom(previous);

            TypographySet = next;
        }

        if (TypographySet is not null)
            TypographySet.Changed += TypographySet_Changed;

        OnPropertyChanged(nameof(HasTypographyOptions));
        OnPropertyChanged(nameof(HasActiveTypographyCustomizations));

        SyncFromTypographySet();
    }

    public void UpdateRenderingOptions()
    {
        if (SelectedFace is null || SelectedChar is null || SelectedFaceAnalysis is null)
            return;

        RenderingOptions = new CharacterRenderingOptions(
            SelectedFace,
            GetEffectiveCharFeatureInfos(),
            Settings.GridSize / 2f,
            SelectedChar.Analysis,
            SelectedFaceAnalysis.VariationAxis)
        {
            ActiveFontFace = SelectedFaceAnalysis.ActiveFace,
            ColorRenderOption = ShowColorGlyphs ? DWriteColorRenderOption.Default : DWriteColorRenderOption.Monochrome
        };
    }

    internal void UpdateDevValues()
    {
        if (SelectedFace is null || SelectedChar is null)
            return;

        UpdateRenderingOptions();
        UpdateRampOptions();

        Providers = (RenderingOptions with { FontSize = 64 }).GetDevProviders(SelectedChar.Char);
        DevProviderType t = SelectedProvider?.Type ?? Settings.SelectedDevProvider;
        SetDev(t);

        XamlPath = $"{SelectedFace.FileName}#{SelectedFace.FamilyName}";
    }

    public void UpdateRampOptions()
    {
        if (RenderingOptions is null)
            return;

        CharacterRenderingOptions ops = RenderingOptions with
        {
            Typography = GetEffectiveFeatureInfos(),
            Axis = SelectedFaceAnalysis.VariationAxis,
            ActiveFontFace = SelectedFaceAnalysis.ActiveFace,
            ColorRenderOption = ShowColorGlyphs ? DWriteColorRenderOption.Default : DWriteColorRenderOption.Monochrome
        };
        foreach (RampOption ramp in Ramps)
            ramp.Option = ops;
    }

    public void UpdateRampGlyphBounds(bool isEnabled)
    {
        foreach (RampOption ramp in Ramps)
            ramp.ShowGlyphBounds = isEnabled;
    }

    private Character FindCharacterByUnicodeIndex(uint unicodeIndex)
    {
        if (Chars is FontCharacterList fcl)
            return fcl.TryGetCharacter(unicodeIndex, out Character c) ? c : null;

        int low = 0;
        int high = Chars.Count - 1;
        while (low <= high)
        {
            int mid = (low + high) >>> 1;
            Character cur = Chars[mid];
            if (unicodeIndex < cur.UnicodeIndex)
                high = mid - 1;
            else if (unicodeIndex > cur.UnicodeIndex)
                low = mid + 1;
            else
                return cur;
        }

        return null;
    }

    private Character GetFirstDefaultCharacter()
    {
        if (Chars is FontCharacterList fcl)
            return fcl.GetFirstNonWhitespaceCharacter();

        for (int i = 0; i < Chars.Count; i++)
        {
            Character c = Chars[i];
            if (!Windows.Data.Text.UnicodeCharacters.IsWhitespace(c.UnicodeIndex))
                return c;
        }

        return Chars.Count > 0 ? Chars[0] : null;
    }

    public void SetDefaultChar(int idx = -1)
    {
        if (Chars == null)
            return;

        bool set = idx >= 0;
        if (idx < 0)
            idx = Settings.LastSelectedCharIndex;

        if (idx >= 0
            && FindCharacterByUnicodeIndex((uint)idx) is Character lastSelectedChar
            && SelectedFace.Face.HasCharacter(lastSelectedChar.UnicodeIndex))
        {
            SelectedChar = new(SelectedFace, lastSelectedChar, this);
        }
        else
        {
            // Fonts with out a CMAP table will have no Characters
            // e.g. Rohingya Gonya Leyka Noories
            Character c = GetFirstDefaultCharacter();
            SelectedChar = c is not null ? new(SelectedFace, c, this) : null;
        }

        if (set)
            _blockChar = false;
    }

    [RelayCommand]
    public void SetDisplayMode(int index)
    {
        DisplayMode = (FontDisplayMode)index;
    }

    public void ChangeDisplayMode()
    {
        DisplayMode = DisplayMode switch
        {
            FontDisplayMode.CharacterMapState => FontDisplayMode.GlyphMapState,
            FontDisplayMode.GlyphMapState => FontDisplayMode.LigaturesState,
            FontDisplayMode.LigaturesState => FontDisplayMode.OpenTypeState,
            FontDisplayMode.OpenTypeState => FontDisplayMode.TypeRampState,
            _ => FontDisplayMode.CharacterMapState
        };
    }

    public string GetCharName(Character c)
    {
        if (SelectedFace == null || c == null)
            return null;

        return SelectedFaceAnalysis.GetDescription(c, allowUnihan: true);
    }

    public string GetCharDescription(Character c)
    {
        if (SelectedFace == null || c == null)
            return null;

        if (GlyphService.GetCharacterKeystroke(c.UnicodeIndex) is string k)
            return $"{c.UnicodeString} - {k}";
        else
            return c.UnicodeString;
    }


    [RelayCommand]
    private void SetDev(DevProviderType type) //, bool save = true)
    {
        if (Providers?.FirstOrDefault(p => p.Type == type) is DevProviderBase p)
        {
            SelectedProvider = p;
            if (true)
                Settings.SelectedDevProvider = type;
        }
    }

    [RelayCommand]
    internal Task SavePngAsync(ExportParameters args)
    {
        return SaveGlyphAsync(ExportFormat.Png, args);
    }

    [RelayCommand]
    internal Task SaveSvgAsync(ExportParameters args)
    {
        return SaveGlyphAsync(ExportFormat.Svg, args);
    }

    internal async Task SaveGlyphAsync(ExportFormat format, ExportParameters args)
    {
        Character character = SelectedChar.Char;
        DWriteTextLayoutAnalysis analysis = SelectedChar.Analysis;

        if (args.Character != null)
        {
            character = args.Character;
            analysis = SelectedChar.GetCharAnalysis(args.Character, SelectedFaceAnalysis.ActiveFace);
        }

        List<TypographyFeatureInfo> exportTypography;
        if (args.TypographyCollection is { FeatureCount: > 0 } col)
        {
            exportTypography = new((int)col.FeatureCount);
            foreach (DWriteTypographyFeature f in col.Features)
                exportTypography.Add(new(f.Name, parameter: f.Parameter));
        }
        else if (args.Typography is { Feature: not DWriteTypographyFeatureName.None } single)
            exportTypography = [single];
        else
            exportTypography = GetEffectiveCharFeatureInfos();

        ExportResult result = await ExportManager.ExportGlyphAsync(
            new(format, args.Style)
            {
                Font = SelectedFont.Font,
                Options = RenderingOptions with
                {
                    Analysis = analysis,
                    Typography = exportTypography,
                    ActiveFontFace = SelectedFaceAnalysis?.ActiveFace ?? RenderingOptions.ActiveFontFace,
                    Axis = SelectedFaceAnalysis?.VariationAxis ?? RenderingOptions.Axis,
                },
                PreferredColorType = args.PreferredColorStyle
            },
            character);

        if (result.State == ExportState.Succeeded)
            Notify(result);
    }

    public async Task<bool> LoadFromFileArgsAsync(FileActivatedEventArgs args)
    {
        IsExternalFile = true;
        IsLoading = true;
        try
        {
            if (args.Files.FirstOrDefault() is StorageFile file
                && await FontImporter.LoadFromFileAsync(file) is { } font)
            {
                SourceFile = file;
                IsLoading = false;

                SelectedFont = new(font);
                SetDefaultChar();
                return true;
            }

            await DialogService.ShowMessageAsync(
                Localization.Get("InvalidFontMessage"),
                Localization.Get("InvalidFontTitle"));

            Ioc.Default.ViewService().CloseCurrentView();

            return false;
        }
        finally
        {
            IsLoading = false;
        }
    }

    public async void ImportFile()
    {
        ImportButtonEnabled = false;

        IsLoading = true;
        try
        {
            List<StorageFile> items = new() { SourceFile };
            if (await FontImporter.ImportFontsAsync(items) is { } result
                && (result.Imported.Count > 0 || result.Existing.Count > 0))
            {
                await Ioc.Default.ViewService().ActivateMainWindowAsync();
                await Task.Delay(100);
                await Ioc.Default.ViewService().MainView.RunOnAsync(() =>
                {
                    Messenger.Send(new ImportMessage(result));
                });
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    public void OpenSelectedFontInWindow()
    {
        if (SelectedFont is FontItem item)
        {
            _ = FontMapView.CreateNewViewForFontAsync(item.Font, null, RenderingOptions);
        }
    }

    public void OpenQuickCompare()
    {
        _ = QuickCompareView.CreateWindowAsync(new(false));
    }

    public async Task RequestCopyToClipboardAsync(CopyToClipboardMessage message)
    {
        if (message.CopyType is DevValueType.Char
            && await Utils.TryCopyToClipboardAsync(message, this))
        {
            string key = message.DataType switch
            {
                CopyDataType.SVG => "NotificationCopiedSVG",
                CopyDataType.PNG => "NotificationCopiedPNG",
                _ => "NotificationCopied"
            };

            Notify(Localization.Get(key), 2500);
        }
    }

    public async void LaunchInstall()
    {
        var path = FontFinder.GetAppPath(SelectedFaceAnalysis.Analysis.FilePath).ToLower();
        var file = await StorageFile.GetFileFromApplicationUriAsync(new Uri(path));
        var result = await Launcher.LaunchFileAsync(file, new LauncherOptions { DisplayApplicationPicker = true });
    }

    public async void CopySequence()
    {
        if (await Utils.TryCopyToClipboardAsync(Sequence, this))
            Notify(Localization.Get("NotificationCopied"), 2500);
    }
    public void ClearSequence() => Sequence = string.Empty;
    public void IncreaseCharacterSize() => Settings.ChangeGridSize(4);
    public void DecreaseCharacterSize() => Settings.ChangeGridSize(-4);
    public void ShowPane() => Settings.EnablePreviewPane = true;
    public void HidePane() => Settings.EnablePreviewPane = false;
    public void ShowCopyPane() => Settings.EnableCopyPane = true;
    public void HideCopyPane() => Settings.EnableCopyPane = false;
    public void ToggleUnihan() => ShowingUnihan = !ShowingUnihan;

    public int AddCharToSequence(int start, int length, CharacterAnalysisModel c, Character fallback = null, TypographyVariation typography = null)
    {
        typography ??= SelectedTypography;

        string character = null;

        if (c is not null)
        {
            character = c.Char.Char;

            // If we have typography applied, check to see in the glyph exists as a mapped character,
            // and if so use that instead.
            if (Settings.CopyTypographicVariantsAsMappedChars 
                && typography != TypographyVariation.None 
                && c.Variations.FirstOrDefault(v => v.Feature == typography.Feature) 
                    is TypographyVariation { IsVariationMapped: true } variation)
                character = (Character.Get(variation.FaceCharacterMapping)).Char;
        }
        else if (fallback is not null)
            character = fallback.Char;

        if (string.IsNullOrEmpty(character))
            return 0;

        string s = Sequence ?? string.Empty;
        start = Math.Clamp(start, 0, s.Length);
        if (s.Length > 0 && length > 0)
        {
            length = Math.Min(length, s.Length - start);

            // Avoid splitting existing surrogate pairs when removing
            if (start > 0 && start < s.Length && char.IsLowSurrogate(s[start]) && char.IsHighSurrogate(s[start - 1]))
            {
                start--;
                length++;
            }
            int end = start + length;
            if (end > 0 && end < s.Length && char.IsLowSurrogate(s[end]) && char.IsHighSurrogate(s[end - 1]))
                length++;

            s = s.Remove(start, Math.Min(length, s.Length - start));
        }

        // Avoid splitting an existing surrogate pair when inserting
        if (start > 0 && start < s.Length && char.IsLowSurrogate(s[start]) && char.IsHighSurrogate(s[start - 1]))
            start++;

        Sequence = s.Insert(start, character);
        return character.Length;
    }

}

public enum SearchSource
{
    AutoProperty,
    ManualSubmit
}
