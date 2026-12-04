using CharacterMap.Models;
using CommunityToolkit.Mvvm.Input;
using System.Collections;
using Windows.UI;
using Windows.UI.Xaml.Documents;
using Windows.UI.Xaml.Media;

namespace CharacterMap.ViewModels;

public partial class FaceAnalysisModel : ViewModelBase, IFaceSearchSource
{
    public CMFontFace Face { get; }

    [ObservableProperty] IReadOnlyList<DWriteFontAxis> _variationAxis = [];

    [ObservableProperty] IReadOnlyList<Suggestion> _rampOptions;

    [ObservableProperty] DWriteFontFace _activeFace;

    public bool HasFontOptions { get; }

    public bool ShowColorGlyphs => Face.DirectWriteProperties.IsColorFont
        && !(Analysis.HasBitmapSVGGlyphs && !Analysis.HasCOLRGlyphs && !Analysis.HasBitmapGlyphs);

    public FontAnalysis Analysis { get; }

    public IReadOnlyList<FontPalette> Palettes => Analysis.Palettes;

    public bool HasPalettes => Analysis.HasPalettes;

    public bool IsMDL2Font { get; }

    public FontFamily FontFamily { get; }

    public GlyphCollection Glyphs => field ??= new(Face);

    private IReadOnlyList<LigatureGroup> _ligatures;
    public IReadOnlyList<LigatureGroup> Ligatures => _ligatures ??= (Face is not null ? TypographyAnalyzer.GetLigatures(Face) : []);

    public int TotalLigaturesCount => Ligatures.Sum(g => g.Count);

    public int LigatureFeatureCount => Ligatures.Count;

    public bool HasLigatures => Ligatures.Count > 0;

    public string LigaturesSummary => Localization.Get("LigaturesSummaryString", TotalLigaturesCount, LigatureFeatureCount);
    public string OpenTypeSummary => Localization.Get("OpenTypeSummaryString", TotalOpenTypeSubstitutionsCount, OpenTypeFeatureCount);

    private IReadOnlyList<OpenTypeFeatureGroup> _openTypeFeatures;
    public IReadOnlyList<OpenTypeFeatureGroup> OpenTypeFeatures => _openTypeFeatures ??= (Face is not null ? TypographyAnalyzer.GetOpenTypeFeatures(this) : []);

    public int TotalOpenTypeSubstitutionsCount => OpenTypeFeatures.Sum(g => g.Count);

    public int OpenTypeFeatureCount => OpenTypeFeatures.Count;

    public bool HasOpenTypeFeatures => OpenTypeFeatures.Count > 0;

    public StyleSimulations StyleSimulation { get; }

    public bool ShouldUseDWriteRendering(DWriteTypographyCollection typography = null) =>
        (Analysis.COLRVersion == 1 && Utils.SupportsColrV1)
        || Analysis.HasVariationAxis
        || Face.DirectWriteProperties.HasBrokenItalics
        || HasNonXamlTypography(typography);

    public static bool HasNonXamlTypography(DWriteTypographyCollection typography)
    {
        if (typography is null || typography.FeatureCount == 0)
            return false;

        foreach (DWriteTypographyFeature f in typography.Features)
        {
            if (f.Name == DWriteTypographyFeatureName.None)
                continue;

            OpenTypeFeatureDescriptor desc = OpenTypeFeatureMetadata.Get(f.Name);
            if (!desc.IsXamlSupported)
                return true;

            if (f.Parameter > 1 && !TypographySetter.IsXamlIndexedFeature(f.Name))
                return true;
        }

        return false;
    }

    private Task<Uri> _loadingTask = null;



    public FaceAnalysisModel(CMFontFace face, bool loadFull = true)
    {
        if (face is null)
            return;

        Face = face;
        Analysis = TypographyAnalyzer.Analyze(this);
        StyleSimulation = face.DirectWriteProperties.Simulations;

        if (loadFull is false)
        {
            UpdateActiveFace();
            return;
        }

        IsMDL2Font = FontFinder.IsMDL2(face);
        FontFamily = new(face.Source);
        HasFontOptions = face.HasXamlTypographyFeatures; //  || sAnalysis.ContainsVectorColorGlyphs;
        UpdateVariations();
        UpdateRampOptions();
    }

    public void UpdateVariations()
    {
        VariationAxis =
            Analysis?.Axis?.Where(a => (a.Attribute & DWriteFontAxisAttribute.Variable) != 0).ToList()
            ?? [];

        UpdateActiveFace();
    }

    public void UpdateActiveFace()
    {
        if (VariationAxis is { Count: > 0 } || StyleSimulation != StyleSimulations.None)
        {
            var old = ActiveFace;

            ActiveFace = Face.Face.CreateVariant(StyleSimulation, VariationAxis);

            if (old is { IsVariant: true })
                old.ReleaseResources();
        }
        else
            ActiveFace = Face.Face;
    }

    public void UpdateRampOptions()
    {
        RampOptions = GetRampOptions(Face);
    }

    private IReadOnlyList<Suggestion> GetRampOptions(CMFontFace variant)
    {
        if (variant == null)
            return [];

        var list = GlyphService.GetRampOptions();

        if (variant?.TryGetSampleText() is String s)
            list.Insert(0, new Suggestion(Localization.Get("SuggestOptionSample/Text"), s));

        if (Unicode.ContainsRange(variant, UnicodeRange.Emoticons))
        {
            string emoji = "😂😍😭💁👍💋🐱🦉🌺🌲🍓🍕🎂🏰🏠🚄🚒🛫🛍";
            if (!list.Any(s => s.Text == emoji))
                list.Add(new Suggestion(Localization.Get("SuggestOptionEmoji/Text"), emoji));
        }

        return list;
    }




    //------------------------------------------------------
    //
    // Searching
    //
    //------------------------------------------------------

    public Dictionary<Character, string> SearchMap { get; set; }

    /// <summary>
    /// Attempts to return the font's own defined name for a glyph
    /// </summary>
    /// <param name="c"></param>
    /// <returns></returns>
    public string GetDefinedCharacterName(Character c)
    {
        if (SearchMap is null)
            TypographyAnalyzer.PrepareSearchMap(this, Analysis);

        if (SearchMap != null && SearchMap.TryGetValue(c, out string mapping) && !string.IsNullOrWhiteSpace(mapping))
            return mapping;

        return null;
    }

    public string GetDescription(Character c, bool allowUnihan = false)
    {
        if (SearchMap == null
            || !SearchMap.TryGetValue(c, out string mapping)
            || string.IsNullOrWhiteSpace(mapping))
        {
            string name = GlyphService.GetCharacterDescription(c.UnicodeIndex, this.Face);

            if (allowUnihan
                && string.IsNullOrWhiteSpace(name)
                && Unicode.CouldBeUnihan(c.UnicodeIndex)
                && GlyphService.GetUnihanData(c.UnicodeIndex)?.Definition is { } def)
                name = def.Description;

            return name;
        }

        return GlyphService.TryGetAGLFNName(mapping);
    }




    //------------------------------------------------------
    //
    // Glyphs
    //
    //------------------------------------------------------

    private Dictionary<uint, LigatureModel> _ligatureMap;

    public bool TryGetLigature(uint glyphIndex, out LigatureModel ligature)
    {
        if (_ligatureMap is null)
        {
            Dictionary<uint, LigatureModel> map = [];
            foreach (LigatureGroup group in Ligatures)
                foreach (LigatureModel lig in group.Ligatures)
                    map.TryAdd(lig.LigatureGlyph, lig);
            _ligatureMap = map;
        }
        return _ligatureMap.TryGetValue(glyphIndex, out ligature);
    }

    //[RelayCommand]
    //public Task<Uri> LoadGlyphFontAsync()
    //{
    //    if (Glyphs.FontUri is not null)
    //        return Task.FromResult(Glyphs.FontUri);

    //    if (Face is null)
    //        return Task.FromResult<Uri>(null);

    //    return _loadingTask ??= LoadGlyphFontInternalAsync();
    //}

    //private async Task<Uri> LoadGlyphFontInternalAsync()
    //{
    //    await Glyphs.LoadMoreItemsAsync(10).AsTask();
    //    return Glyphs.FontUri;
    //}
}


[DebuggerDisplay("TV {DisplayName}, IsMapped: {IsVariationMapped}")]
public class TypographyVariation
{
    public static TypographyVariation None { get; } = new();

    public TypographyVariation() { }

    public TypographyVariation(TypographyFeatureInfo feature)
    {
        Feature = feature;
    }

    public TypographyFeatureInfo Feature { get; set; } = TypographyFeatureInfo.None;

    /// <summary>
    /// If <see cref="IsVariationMapped"/> is true, this represents the Unicode character mapping for the typography variation.
    /// </summary>
    public int FaceCharacterMapping { get; set; } = -1;

    /// <summary>
    /// If true, the typographic variation glyph is also mapped as a Unicode character in the font face. 
    /// This means that the variation can be accessed directly as a character, rather than just as a typography feature.
    /// </summary>
    public bool IsVariationMapped => FaceCharacterMapping >= 0;

    public bool IsNone => Feature == TypographyFeatureInfo.None;

    public string DisplayName => Feature?.DisplayName;

    public override string ToString() => DisplayName;

    public override bool Equals(object obj) => obj is TypographyVariation other && Equals(Feature, other.Feature);

    public override int GetHashCode() => Feature?.GetHashCode() ?? 0;
}

public partial class CharacterAnalysisModel : ViewModelBase, IEquatable<CharacterAnalysisModel>
{
    private static IReadOnlyList<NamedTag> _emptyRenderOptions = [ new("Default", DWriteColorRenderOption.Default)];

    public static NamedTag DefaultRenderOption = new("Default", DWriteColorRenderOption.Default);
    public static NamedTag SVGRenderOption = new("SVG", DWriteColorRenderOption.Default);
    public static NamedTag PNGRenderOption = new("PNG", DWriteColorRenderOption.Default);
    public static NamedTag JPGRenderOption = new("JPG", DWriteColorRenderOption.Default);
    public static NamedTag BMPRenderOption = new("BMP", DWriteColorRenderOption.Default);
    public static NamedTag TIFFRenderOption = new("TIFF", DWriteColorRenderOption.Default);
    public static NamedTag ColrV0RenderOption = new("COLRv0", DWriteColorRenderOption.ColrV0);
    public static NamedTag ColrV1RenderOption = new("COLRv1", DWriteColorRenderOption.ColrV1);
    public static NamedTag MonoRenderOption = new("Mono", DWriteColorRenderOption.Monochrome);

    private NativeInterop _interop = Utils.GetInterop();

    public Character Char { get; }

    public bool SupportsCOLRv1 => _analysis is not null && (_analysis.SupportsColrV1 || _analysis.GlyphFormats.Has(GlyphImageFormat.ColrPaintTree));
    public bool SupportsCOLRv0 => _analysis is not null && (_analysis.SupportsColrV0 || _analysis.GlyphFormats.Has(GlyphImageFormat.Colr));

    [ObservableProperty] bool _isSvgChar;
    [ObservableProperty][NotifyPropertyChangedFor(nameof(SupportsCOLRv1), nameof(SupportsCOLRv0))] DWriteTextLayoutAnalysis _analysis;
    [ObservableProperty] List<TypographyVariation> _variations;
    [ObservableProperty] UnihanData _unihanData;
    [ObservableProperty] IReadOnlyList<ushort> _glyphIndices;
    [ObservableProperty] IReadOnlyList<int> _paletteIndices;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMultipleGlyphs), nameof(HasGlyphs), nameof(GlyphHeader))]
    IReadOnlyList<GlyphCharacter> _glyphs;

    public IReadOnlyList<NamedTag> ColorRenderOptions = _emptyRenderOptions;
    public NamedTag DefaultTag { get; }
    public bool HasColorRenderOptions { get; private set; }
    public ItemsSelectionModel ColrRenderItems { get; }

    public bool HasMultipleGlyphs => GlyphIndices is { Count: > 1 };
    public bool HasGlyphs => GlyphIndices is { Count: > 0 };
    public string GlyphHeader => HasMultipleGlyphs ? Localization.Get("TxtGlyphsHeader") : Localization.Get("TxtGlyphHeader");
    //public string GlyphSummary => GlyphIndices switch
    //{
    //    null or { Count: 0 } => null,
    //    [ushort single] => $"Glyph {single}",
    //    _ => $"Glyphs: {string.Join(", ", GlyphIndices)}"
    //};

    private readonly FontMapViewModel _vm;
    private readonly CMFontFace face;

    public CharacterAnalysisModel(CMFontFace face, Character c, FontMapViewModel vm, NamedTag defaultTag = null)
    {
        if (c is null || face is null || vm is null)
            return; // we are empty shell;

        this.face = face;
        Char = c;
        _vm = vm;
        Analysis = GetCharAnalysis(c, vm.SelectedFaceAnalysis?.ActiveFace ?? face.Face);
        Variations = TypographyAnalyzer.GetCharacterVariations(face, c);
        IsSvgChar = Analysis.GlyphFormats.Has(GlyphImageFormat.Svg);
        UnihanData = GlyphService.GetUnihanData(c.UnicodeIndex);
        UpdateGlyphIndices();

        // Build Color Render Options
        (bool hasColorOptions, ItemsSelectionModel colrItems) = CreateColorOptions(Analysis, vm.ShowColorGlyphs, defaultTag);
        HasColorRenderOptions = hasColorOptions;
        ColrRenderItems = colrItems;
        ColorRenderOptions = (IReadOnlyList<NamedTag>)colrItems.ItemsSource;
        DefaultTag = (NamedTag)colrItems.SelectedItem;
    }

    public static (bool HasOptions, ItemsSelectionModel ColrItems) CreateColorOptions(DWriteTextLayoutAnalysis analysis, bool color, NamedTag defaultTag = null)
    {
        if (analysis is null)
            return (false, new() { ItemsSource = _emptyRenderOptions, SelectedItem = DefaultRenderOption });

        bool supportsColrV1 = analysis.SupportsColrV1 || analysis.GlyphFormats.Has(GlyphImageFormat.ColrPaintTree);
        bool supportsColrV0 = analysis.SupportsColrV0 || analysis.GlyphFormats.Has(GlyphImageFormat.Colr);
        bool isSvg = analysis.GlyphFormats.Has(GlyphImageFormat.Svg);

        IReadOnlyList<NamedTag> colorRenderOptions = _emptyRenderOptions;
        bool hasColorRenderOptions = false;

        if (supportsColrV0 || supportsColrV1)
        {
            List<NamedTag> options = [];
          
            if (supportsColrV0)
                options.Add(ColrV0RenderOption);

            if (supportsColrV1)
                options.Add(ColrV1RenderOption);

            options.Add(MonoRenderOption);
            colorRenderOptions = options;
            hasColorRenderOptions = true;
            if (defaultTag is null || defaultTag == DefaultRenderOption)
                defaultTag = color ? ColrV1RenderOption : MonoRenderOption;
        }
        else if (isSvg)
            CreateOp(SVGRenderOption);
        else if (analysis.GlyphFormats.Has(GlyphImageFormat.Png))
            CreateOp(PNGRenderOption);
        else if (analysis.GlyphFormats.Has(GlyphImageFormat.Jpeg))
            CreateOp(JPGRenderOption);
        else if (analysis.GlyphFormats.Has(GlyphImageFormat.PremultipliedB8G8R8A8))
            CreateOp(BMPRenderOption);
        else if (analysis.GlyphFormats.Has(GlyphImageFormat.Tiff))
            CreateOp(TIFFRenderOption);

        void CreateOp(NamedTag tag)
        {
            colorRenderOptions = [tag, MonoRenderOption];
            hasColorRenderOptions = true;
            if (defaultTag is null || defaultTag == DefaultRenderOption)
                defaultTag = color? tag : MonoRenderOption;
        }

        defaultTag ??= DefaultRenderOption;
        ItemsSelectionModel items = new() { ItemsSource = colorRenderOptions, SelectedItem = defaultTag };
        return (hasColorRenderOptions, items);
    }

    public void UpdateAnalysis(TypographyFeatureInfo typography = null, DWriteFontFace fontFace = null)
    {
        DWriteTypographyCollection col = null;
        if (typography is not null)
        {
            col = new();
            if (typography.Feature != DWriteTypographyFeatureName.None)
                col.AddFeature(typography.Feature, typography.Parameter);
        }
        UpdateAnalysis(col, fontFace);
    }

    public void UpdateAnalysis(DWriteTypographyCollection typography, DWriteFontFace fontFace = null)
    {
        Analysis = GetCharAnalysis(Char, fontFace ?? _vm?.SelectedFaceAnalysis?.ActiveFace ?? face.Face, typography);
        IsSvgChar = Analysis.GlyphFormats.Has(GlyphImageFormat.Svg);
        UpdateGlyphIndices();
    }

    private void UpdateGlyphIndices()
    {
        // TODO: Palettes implementation is stupid and useless.
        // Palettes should actually be a list that contains a list of glyphs for each palette.

        if (Char is GlyphCharacter gc)
        {
            GlyphIndices = [gc.GlyphIndex];
            //PaletteIndices = [gc.PaletteIndex];
            Glyphs = [gc];
        }
        else if (Analysis?.GlyphIndices is { Count: > 0 } indices)
        {
            GlyphIndices = [.. indices];
            //IReadOnlyList<int> palettes = Analysis.PaletteIndices;
            IReadOnlyList<Color> colors = Analysis.Colors;
            //PaletteIndices = palettes is { Count: > 0 } ? [.. palettes] : [];

            List<GlyphCharacter> glyphs = new(indices.Count);
            for (int i = 0; i < indices.Count; i++)
            {
                //int paletteIndex = palettes is { Count: > 0 } && i < palettes.Count ? palettes[i] : -1;
                Color? color = colors is { Count: > 0 } && i < colors.Count ? colors[i] : null;
                glyphs.Add(new(indices[i], -1, color));
            }

            Glyphs = glyphs;
        }
        else if (Analysis?.Indicies is { Length: > 0 } runIndices)
        {
            List<ushort> list = [.. runIndices.SelectMany(r => r)];
            GlyphIndices = list;
            PaletteIndices = [];
            Glyphs = [.. list.Select(i => new GlyphCharacter(i))];
        }
        else
        {
            GlyphIndices = [];
            PaletteIndices = [];
            Glyphs = [];
        }
    }

    public DWriteTextLayoutAnalysis GetCharAnalysis(Character c, DWriteFontFace face, TypographyFeatureInfo typography = null)
    {
        DWriteTypographyCollection col = null;
        if (typography is not null)
        {
            col = new();
            if (typography.Feature != DWriteTypographyFeatureName.None)
                col.AddFeature(typography.Feature, typography.Parameter);
        }
        return GetCharAnalysis(c, face, col);
    }

    public DWriteTextLayoutAnalysis GetCharAnalysis(Character c, DWriteFontFace face, DWriteTypographyCollection typography)
    {
        if (c is GlyphCharacter gc)
            return _interop.AnalyzeGlyphLayout(face, gc.GlyphIndex);

        DWriteTextLayoutDefinition layoutDef = new()
        {
            FontFace = face,
            EnableColorFonts = true,
            FontSize = (float)Core.Converters.GetFontSize(Settings.GridSize),
            RequestedHeight = Settings.GridSize,
            RequestedWidth = Settings.GridSize,
            Text = c.Char,
            Typography = typography ?? _vm?.SelectedCharTypographyCollection ?? _vm?.ActiveTypographyCollection ?? new()
        };

        return _interop.AnalyzeCharacterLayout(layoutDef);
    }

    #region Equality Overrides

    public override bool Equals(object obj)
    {
        return Equals(obj as CharacterAnalysisModel);
    }

    public bool Equals(CharacterAnalysisModel other)
    {
        return other is not null &&
               EqualityComparer<Character>.Default.Equals(Char, other.Char) &&
               EqualityComparer<FontMapViewModel>.Default.Equals(_vm, other._vm) &&
               EqualityComparer<CMFontFace>.Default.Equals(face, other.face);
    }

    public override int GetHashCode()
    {
        int hashCode = -831823616;
        hashCode = hashCode * -1521134295 + EqualityComparer<Character>.Default.GetHashCode(Char);
        hashCode = hashCode * -1521134295 + EqualityComparer<FontMapViewModel>.Default.GetHashCode(_vm);
        hashCode = hashCode * -1521134295 + EqualityComparer<CMFontFace>.Default.GetHashCode(face);
        return hashCode;
    }

    public static bool operator ==(CharacterAnalysisModel left, CharacterAnalysisModel right)
    {
        return EqualityComparer<CharacterAnalysisModel>.Default.Equals(left, right);
    }

    public static bool operator !=(CharacterAnalysisModel left, CharacterAnalysisModel right)
    {
        return !(left == right);
    }

    #endregion
}

public partial class FontMapSearchModel : ViewModelBase
{
    private Debouncer _debouncer { get; } = new();
    private ConcurrencyToken.ConcurrencyTokenGenerator _tokenFactory { get; } = new();
    private FaceAnalysisModel _face;
    private IReadOnlyList<UnicodeRangeModel> _categories;

    [ObservableProperty] string _query;
    [ObservableProperty] IEnumerable _results;
    [ObservableProperty] bool _isGrouped;
    [ObservableProperty] bool _isSearching;

    partial void OnQueryChanged(string value)
    {
        DebounceSearch(value, Settings.InstantSearchDelay, SearchSource.AutoProperty);
    }

    public void SetContext(FaceAnalysisModel face, IReadOnlyList<UnicodeRangeModel> categories)
    {
        _face = face;
        _categories = categories;
    }

    public void Clear()
    {
        _tokenFactory.GenerateToken(); // Invalidate inflight searches
        //Query = string.Empty;
        Results = null;
        IsGrouped = false;
        IsSearching = false;
    }

    public void DebounceSearch(string query, int delayMilliseconds = 500, SearchSource from = SearchSource.AutoProperty)
    {
        if (from == SearchSource.AutoProperty && !Settings.UseInstantSearch)
            return;
        if (from == SearchSource.ManualSubmit || delayMilliseconds <= 0)
            Search(query);
        else
            _debouncer.Debounce(delayMilliseconds, () => Search(query));
    }

    public async void Search(string query)
    {
        if (_face is null || string.IsNullOrWhiteSpace(query))
        {
            Results = null;
            IsGrouped = false;
            return;
        }
        ConcurrencyToken token = _tokenFactory.GenerateToken();
        IsSearching = true;
        try
        {
            IReadOnlyList<IGlyphData> results = await GlyphService.SearchAsync(query, _face);
            if (!token.IsValid())
                return;
            IsGrouped = false;
            if (results is null || results.Count == 0)
            {
                Results = null;
                return;
            }
            // Group search results if filtering is active on glyph categories
            if (_categories is not null && _categories.Any(c => !c.IsSelected))
            {
                if (SearchResultsGroup.CreateGroups(results, _categories) is { } groups
                    && groups.HasHiddenResults)
                {
                    IsGrouped = true;
                    Results = groups;
                    return;
                }
            }
            Results = results;
        }
        finally
        {
            if (token.IsValid())
                IsSearching = false;
        }
    }
}