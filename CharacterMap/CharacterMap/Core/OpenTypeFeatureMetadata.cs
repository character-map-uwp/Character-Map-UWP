namespace CharacterMap.Core;

public enum TypographyFeatureGroupKind
{
    Ligatures,
    Capitals,
    NumeralStyle,
    NumeralWidth,
    Fractions,
    StylisticSets,
    CharacterVariants,
    AlternatesAndSwashes,
    EastAsianLanguage,
    EastAsianWidth,
    EastAsianOther,
    Other,
    VerticalPosition,
    Internal
}

public enum TypographyGroupSelectionMode
{
    MultiSelect,
    Exclusive
}

public enum TypographyControlKind
{
    Toggle,
    ExclusiveOption,
    IndexedAlternate
}

public sealed record OpenTypeFeatureDescriptor(
    DWriteTypographyFeatureName Feature,
    TypographyFeatureGroupKind Group,
    TypographyControlKind ControlKind,
    bool IsDefaultOn = false,
    bool IsHidden = false,
    bool IsInternal = false,
    bool RequiresTextRun = false,
    uint MaxParameter = 1,
    bool IsXamlSupported = false);

public static class OpenTypeFeatureMetadata
{
    private const uint TagAalt = 0x746C6161; // 'aalt' - Access All Alternates
    private const uint TagNumr = 0x726D756E; // 'numr' - Numerators
    private const uint TagDnom = 0x6D6F6E64; // 'dnom' - Denominators
    private const uint TagInit = 0x74696E69; // 'init' - Initial Forms
    private const uint TagMedi = 0x6964656D; // 'medi' - Medial Forms
    private const uint TagFina = 0x616E6966; // 'fina' - Terminal (Final) Forms
    private const uint TagIsol = 0x6C6F7369; // 'isol' - Isolated Forms
    private const uint TagVkna = 0x616E6B76; // 'vkna' - Vertical Kana Alternates
    private const uint TagDist = 0x74736964; // 'dist' - Distances
    private const uint TagAbvm = 0x6D766261; // 'abvm' - Above-base Mark Positioning
    private const uint TagBlwm = 0x6D776C62; // 'blwm' - Below-base Mark Positioning
    private const uint TagAbvs = 0x73766261; // 'abvs' - Above-base Substitutions
    private const uint TagBlws = 0x73776C62; // 'blws' - Below-base Substitutions
    private const uint TagPsts = 0x73747370; // 'psts' - Post-base Substitutions
    private const uint TagPres = 0x73657270; // 'pres' - Pre-base Substitutions
    private const uint TagAkhn = 0x6E686B61; // 'akhn' - Akhand
    private const uint TagRphf = 0x66687072; // 'rphf' - Reph Form
    private const uint TagRkrf = 0x66726B72; // 'rkrf' - Rakar Forms
    private const uint TagPref = 0x66657270; // 'pref' - Pre-base Forms
    private const uint TagCjct = 0x74636A63; // 'cjct' - Conjunct Forms
    private const uint TagVatu = 0x75746176; // 'vatu' - Vattu Variants
    private const uint TagNukt = 0x746B756E; // 'nukt' - Nukta Forms
    private const uint TagRclt = 0x746C6372; // 'rclt' - Required Contextual Alternates
    private const uint TagRvrn = 0x6E727672; // 'rvrn' - Required Variation Alternates
    private const uint TagRand = 0x646E6172; // 'rand' - Randomize
    private const uint TagPstf = 0x66747370; // 'pstf' - Post-base Forms
    private const uint TagBlwf = 0x66776C62; // 'blwf' - Below-base Forms
    private const uint TagAbvf = 0x66766261; // 'abvf' - Above-base Forms
    private const uint TagCfar = 0x72616663; // 'cfar' - Conjunct Form After Ro
    private const uint TagMed2 = 0x3264656D; // 'med2' - Medial Forms #2
    private const uint TagFin2 = 0x326E6966; // 'fin2' - Terminal Forms #2
    private const uint TagFin3 = 0x336E6966; // 'fin3' - Terminal Forms #3
    private const uint TagStch = 0x68637473; // 'stch' - Stretching Glyph Decomposition
    private const uint TagLtra = 0x6172746C; // 'ltra' - Left-to-right Alternates
    private const uint TagLtrm = 0x6D72746C; // 'ltrm' - Left-to-right Mirrored Forms
    private const uint TagRtla = 0x616C7472; // 'rtla' - Right-to-left Alternates
    private const uint TagRtlm = 0x6D6C7472; // 'rtlm' - Right-to-left Mirrored Forms

    private static readonly Dictionary<DWriteTypographyFeatureName, OpenTypeFeatureDescriptor> _descriptors = BuildDescriptors();

    private static readonly HashSet<uint> _internalDefaultOnRawTags =
    [
        TagDist, TagAbvm, TagBlwm, TagAbvs, TagBlws, TagPsts, TagPres,
        TagAkhn, TagRphf, TagRkrf, TagPref, TagCjct, TagVatu, TagNukt,
        TagRclt, TagRvrn, TagPstf, TagBlwf, TagAbvf, TagCfar,
        TagMed2, TagFin2, TagFin3, TagStch, TagLtra, TagLtrm, TagRtla, TagRtlm
    ];

    private static readonly HashSet<uint> _internalDefaultOffRawTags =
    [
        TagRand
    ];

    private static Dictionary<DWriteTypographyFeatureName, OpenTypeFeatureDescriptor> BuildDescriptors()
    {
        Dictionary<DWriteTypographyFeatureName, OpenTypeFeatureDescriptor> map = [];

        void Add(OpenTypeFeatureDescriptor d) => map[d.Feature] = d;

        // Sentinel / non-feature tags (not toggleable OpenType features)
        Add(new(DWriteTypographyFeatureName.None, TypographyFeatureGroupKind.Other, TypographyControlKind.Toggle, IsHidden: true));
        Add(new(DWriteTypographyFeatureName.Default, TypographyFeatureGroupKind.Other, TypographyControlKind.Toggle, IsDefaultOn: true, IsHidden: true));

        // Internal / required shaping features (shown at bottom of selector, marked as not intended for user control)
        Add(new(DWriteTypographyFeatureName.GlyphCompositionDecomposition, TypographyFeatureGroupKind.Internal, TypographyControlKind.Toggle, IsDefaultOn: true, IsInternal: true));
        Add(new(DWriteTypographyFeatureName.LocalizedForms, TypographyFeatureGroupKind.Internal, TypographyControlKind.Toggle, IsDefaultOn: true, IsInternal: true));
        Add(new(DWriteTypographyFeatureName.RequiredLigatures, TypographyFeatureGroupKind.Internal, TypographyControlKind.Toggle, IsDefaultOn: true, IsInternal: true, RequiresTextRun: true));
        Add(new(DWriteTypographyFeatureName.MarkPositioning, TypographyFeatureGroupKind.Internal, TypographyControlKind.Toggle, IsDefaultOn: true, IsInternal: true, RequiresTextRun: true));
        Add(new(DWriteTypographyFeatureName.MarkToMarkPositioning, TypographyFeatureGroupKind.Internal, TypographyControlKind.Toggle, IsDefaultOn: true, IsInternal: true, RequiresTextRun: true));
        Add(new(DWriteTypographyFeatureName.CursivePositioning, TypographyFeatureGroupKind.Internal, TypographyControlKind.Toggle, IsDefaultOn: true, IsInternal: true, RequiresTextRun: true));
        Add(new(DWriteTypographyFeatureName.HalfForms, TypographyFeatureGroupKind.Internal, TypographyControlKind.Toggle, IsDefaultOn: true, IsInternal: true, RequiresTextRun: true));
        Add(new(DWriteTypographyFeatureName.HalantForms, TypographyFeatureGroupKind.Internal, TypographyControlKind.Toggle, IsDefaultOn: true, IsInternal: true, RequiresTextRun: true));

        // Capitals (Exclusive)
        Add(new(DWriteTypographyFeatureName.SmallCapitals, TypographyFeatureGroupKind.Capitals, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.SmallCapitalsFromCapitals, TypographyFeatureGroupKind.Capitals, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.PetiteCapitals, TypographyFeatureGroupKind.Capitals, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.PetiteCapitalsFromCapitals, TypographyFeatureGroupKind.Capitals, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.Titling, TypographyFeatureGroupKind.Capitals, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.Unicase, TypographyFeatureGroupKind.Capitals, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));

        // Numeral Style (Exclusive)
        Add(new(DWriteTypographyFeatureName.LiningFigures, TypographyFeatureGroupKind.NumeralStyle, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.OldStyleFigures, TypographyFeatureGroupKind.NumeralStyle, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));

        // Numeral Width (Exclusive)
        Add(new(DWriteTypographyFeatureName.ProportionalFigures, TypographyFeatureGroupKind.NumeralWidth, TypographyControlKind.ExclusiveOption, RequiresTextRun: true, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.TabularFigures, TypographyFeatureGroupKind.NumeralWidth, TypographyControlKind.ExclusiveOption, RequiresTextRun: true, IsXamlSupported: true));

        // Fractions (Exclusive)
        Add(new(DWriteTypographyFeatureName.Fractions, TypographyFeatureGroupKind.Fractions, TypographyControlKind.ExclusiveOption, RequiresTextRun: true, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.AlternativeFractions, TypographyFeatureGroupKind.Fractions, TypographyControlKind.ExclusiveOption, RequiresTextRun: true, IsXamlSupported: true));

        // Vertical Position / Variants (Exclusive)
        Add(new(DWriteTypographyFeatureName.Superscript, TypographyFeatureGroupKind.VerticalPosition, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.Subscript, TypographyFeatureGroupKind.VerticalPosition, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.Ordinals, TypographyFeatureGroupKind.VerticalPosition, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.ScientificInferiors, TypographyFeatureGroupKind.VerticalPosition, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new((DWriteTypographyFeatureName)TagNumr, TypographyFeatureGroupKind.VerticalPosition, TypographyControlKind.ExclusiveOption));
        Add(new((DWriteTypographyFeatureName)TagDnom, TypographyFeatureGroupKind.VerticalPosition, TypographyControlKind.ExclusiveOption));

        // Ligatures (Multi-select; Standard & Contextual are default-on in OpenType/DirectWrite)
        Add(new(DWriteTypographyFeatureName.StandardLigatures, TypographyFeatureGroupKind.Ligatures, TypographyControlKind.Toggle, IsDefaultOn: true, RequiresTextRun: true, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.ContextualLigatures, TypographyFeatureGroupKind.Ligatures, TypographyControlKind.Toggle, IsDefaultOn: true, RequiresTextRun: true, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.DiscretionaryLigatures, TypographyFeatureGroupKind.Ligatures, TypographyControlKind.Toggle, RequiresTextRun: true, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.HistoricalLigatures, TypographyFeatureGroupKind.Ligatures, TypographyControlKind.Toggle, RequiresTextRun: true, IsXamlSupported: true));

        // Stylistic Sets (Multi-select)
        DWriteTypographyFeatureName[] stylisticSets =
        [
            DWriteTypographyFeatureName.StylisticSet1,
            DWriteTypographyFeatureName.StylisticSet2,
            DWriteTypographyFeatureName.StylisticSet3,
            DWriteTypographyFeatureName.StylisticSet4,
            DWriteTypographyFeatureName.StylisticSet5,
            DWriteTypographyFeatureName.StylisticSet6,
            DWriteTypographyFeatureName.StylisticSet7,
            DWriteTypographyFeatureName.StylisticSet8,
            DWriteTypographyFeatureName.StylisticSet9,
            DWriteTypographyFeatureName.StylisticSet10,
            DWriteTypographyFeatureName.StylisticSet11,
            DWriteTypographyFeatureName.StylisticSet12,
            DWriteTypographyFeatureName.StylisticSet13,
            DWriteTypographyFeatureName.StylisticSet14,
            DWriteTypographyFeatureName.StylisticSet15,
            DWriteTypographyFeatureName.StylisticSet16,
            DWriteTypographyFeatureName.StylisticSet17,
            DWriteTypographyFeatureName.StylisticSet18,
            DWriteTypographyFeatureName.StylisticSet19,
            DWriteTypographyFeatureName.StylisticSet20
        ];
        foreach (DWriteTypographyFeatureName ss in stylisticSets)
            Add(new(ss, TypographyFeatureGroupKind.StylisticSets, TypographyControlKind.Toggle, IsXamlSupported: true));

        // Alternates, Swashes, Forms & Spacing (Multi-select, some default-on, some indexed)
        Add(new(DWriteTypographyFeatureName.ContextualAlternates, TypographyFeatureGroupKind.AlternatesAndSwashes, TypographyControlKind.Toggle, IsDefaultOn: true, RequiresTextRun: true, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.Kerning, TypographyFeatureGroupKind.AlternatesAndSwashes, TypographyControlKind.Toggle, IsDefaultOn: true, RequiresTextRun: true, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.StylisticAlternates, TypographyFeatureGroupKind.AlternatesAndSwashes, TypographyControlKind.IndexedAlternate, MaxParameter: 9, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.Swash, TypographyFeatureGroupKind.AlternatesAndSwashes, TypographyControlKind.IndexedAlternate, MaxParameter: 9, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.ContextualSwash, TypographyFeatureGroupKind.AlternatesAndSwashes, TypographyControlKind.IndexedAlternate, MaxParameter: 9, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.AlternateAnnotationForms, TypographyFeatureGroupKind.AlternatesAndSwashes, TypographyControlKind.IndexedAlternate, MaxParameter: 9, IsXamlSupported: true));
        Add(new((DWriteTypographyFeatureName)TagAalt, TypographyFeatureGroupKind.AlternatesAndSwashes, TypographyControlKind.IndexedAlternate, MaxParameter: 9));
        Add(new(DWriteTypographyFeatureName.SlashedZero, TypographyFeatureGroupKind.AlternatesAndSwashes, TypographyControlKind.Toggle, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.HistoricalForms, TypographyFeatureGroupKind.AlternatesAndSwashes, TypographyControlKind.Toggle, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.CaseSensitiveForms, TypographyFeatureGroupKind.AlternatesAndSwashes, TypographyControlKind.Toggle, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.CapitalSpacing, TypographyFeatureGroupKind.AlternatesAndSwashes, TypographyControlKind.Toggle, RequiresTextRun: true, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.MathematicalGreek, TypographyFeatureGroupKind.AlternatesAndSwashes, TypographyControlKind.Toggle, IsXamlSupported: true));
        Add(new((DWriteTypographyFeatureName)TagInit, TypographyFeatureGroupKind.AlternatesAndSwashes, TypographyControlKind.Toggle));
        Add(new((DWriteTypographyFeatureName)TagMedi, TypographyFeatureGroupKind.AlternatesAndSwashes, TypographyControlKind.Toggle));
        Add(new((DWriteTypographyFeatureName)TagFina, TypographyFeatureGroupKind.AlternatesAndSwashes, TypographyControlKind.Toggle));
        Add(new((DWriteTypographyFeatureName)TagIsol, TypographyFeatureGroupKind.AlternatesAndSwashes, TypographyControlKind.Toggle));

        // East Asian Language Forms (Exclusive)
        Add(new(DWriteTypographyFeatureName.Jis78Forms, TypographyFeatureGroupKind.EastAsianLanguage, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.Jis83Forms, TypographyFeatureGroupKind.EastAsianLanguage, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.Jis90Forms, TypographyFeatureGroupKind.EastAsianLanguage, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.Jis04Forms, TypographyFeatureGroupKind.EastAsianLanguage, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.NlcKanjiForms, TypographyFeatureGroupKind.EastAsianLanguage, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.HojoKanjiForms, TypographyFeatureGroupKind.EastAsianLanguage, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.SimplifiedForms, TypographyFeatureGroupKind.EastAsianLanguage, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.TraditionalForms, TypographyFeatureGroupKind.EastAsianLanguage, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.TraditionalNameForms, TypographyFeatureGroupKind.EastAsianLanguage, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));

        // East Asian Widths (Exclusive)
        Add(new(DWriteTypographyFeatureName.FullWidth, TypographyFeatureGroupKind.EastAsianWidth, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.HalfWidth, TypographyFeatureGroupKind.EastAsianWidth, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.ProportionalWidths, TypographyFeatureGroupKind.EastAsianWidth, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.ThirdWidths, TypographyFeatureGroupKind.EastAsianWidth, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.QuarterWidths, TypographyFeatureGroupKind.EastAsianWidth, TypographyControlKind.ExclusiveOption, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.AlternateHalfWidth, TypographyFeatureGroupKind.EastAsianWidth, TypographyControlKind.ExclusiveOption));
        Add(new(DWriteTypographyFeatureName.ProportionalAlternateWidth, TypographyFeatureGroupKind.EastAsianWidth, TypographyControlKind.ExclusiveOption));

        // East Asian Other (Multi-select)
        Add(new(DWriteTypographyFeatureName.ExpertForms, TypographyFeatureGroupKind.EastAsianOther, TypographyControlKind.Toggle, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.RubyNotationForms, TypographyFeatureGroupKind.EastAsianOther, TypographyControlKind.Toggle, IsXamlSupported: true));
        Add(new(DWriteTypographyFeatureName.HorizontalKanaAlternates, TypographyFeatureGroupKind.EastAsianOther, TypographyControlKind.Toggle));
        Add(new((DWriteTypographyFeatureName)TagVkna, TypographyFeatureGroupKind.EastAsianOther, TypographyControlKind.Toggle));
        Add(new(DWriteTypographyFeatureName.VerticalWriting, TypographyFeatureGroupKind.Internal, TypographyControlKind.Toggle, IsInternal: true));
        Add(new(DWriteTypographyFeatureName.VerticalAlternatesAndRotation, TypographyFeatureGroupKind.Internal, TypographyControlKind.Toggle, IsInternal: true));

        return map;
    }

    public static OpenTypeFeatureDescriptor Get(DWriteTypographyFeatureName feature)
    {
        if (_descriptors.TryGetValue(feature, out OpenTypeFeatureDescriptor descriptor))
            return descriptor;

        uint raw = (uint)feature;
        if (_internalDefaultOnRawTags.Contains(raw))
            return new(feature, TypographyFeatureGroupKind.Internal, TypographyControlKind.Toggle, IsDefaultOn: true, IsInternal: true);

        if (_internalDefaultOffRawTags.Contains(raw))
            return new(feature, TypographyFeatureGroupKind.Internal, TypographyControlKind.Toggle, IsInternal: true);

        string tag = DirectWrite.GetTagName(raw);
        if (tag is { Length: 4 } && tag[0] == 'c' && tag[1] == 'v' && char.IsDigit(tag[2]) && char.IsDigit(tag[3]))
            return new(feature, TypographyFeatureGroupKind.CharacterVariants, TypographyControlKind.IndexedAlternate, MaxParameter: 9);

        if (tag is { Length: 4 } && tag[0] == 's' && tag[1] == 's' && char.IsDigit(tag[2]) && char.IsDigit(tag[3]))
            return new(feature, TypographyFeatureGroupKind.StylisticSets, TypographyControlKind.Toggle);

        return new(feature, TypographyFeatureGroupKind.Other, TypographyControlKind.Toggle);
    }

    public static string GetFriendlyDisplayName(DWriteTypographyFeatureName feature, string fallbackDisplayName)
    {
        uint raw = (uint)feature;
        return raw switch
        {
            TagAalt => "Access All Alternates",
            TagNumr => "Numerators",
            TagDnom => "Denominators",
            TagInit => "Initial Forms",
            TagMedi => "Medial Forms",
            TagFina => "Final Forms",
            TagIsol => "Isolated Forms",
            TagVkna => "Vertical Kana Alternates",
            TagDist => "Distances",
            TagAbvm => "Above-base Mark Positioning",
            TagBlwm => "Below-base Mark Positioning",
            TagAbvs => "Above-base Substitutions",
            TagBlws => "Below-base Substitutions",
            TagPsts => "Post-base Substitutions",
            TagPres => "Pre-base Substitutions",
            TagAkhn => "Akhand",
            TagRphf => "Reph Form",
            TagRkrf => "Rakar Forms",
            TagPref => "Pre-base Forms",
            TagCjct => "Conjunct Forms",
            TagVatu => "Vattu Variants",
            TagNukt => "Nukta Forms",
            TagRclt => "Required Contextual Alternates",
            TagRvrn => "Required Variation Alternates",
            TagRand => "Randomize",
            TagPstf => "Post-base Forms",
            TagBlwf => "Below-base Forms",
            TagAbvf => "Above-base Forms",
            TagCfar => "Conjunct Form After Ro",
            TagMed2 => "Medial Forms #2",
            TagFin2 => "Terminal Forms #2",
            TagFin3 => "Terminal Forms #3",
            TagStch => "Stretching Glyph Decomposition",
            TagLtra => "Left-to-right Alternates",
            TagLtrm => "Left-to-right Mirrored Forms",
            TagRtla => "Right-to-left Alternates",
            TagRtlm => "Right-to-left Mirrored Forms",
            _ => FormatDynamicTagName(raw, fallbackDisplayName)
        };
    }

    private static string FormatDynamicTagName(uint raw, string fallbackDisplayName)
    {
        string tag = DirectWrite.GetTagName(raw);
        if (tag is { Length: 4 } && tag[0] == 'c' && tag[1] == 'v' && char.IsDigit(tag[2]) && char.IsDigit(tag[3]))
        {
            int num = ((tag[2] - '0') * 10) + (tag[3] - '0');
            return $"Character Variant {num}";
        }

        return fallbackDisplayName;
    }

    public static TypographyGroupSelectionMode GetGroupSelectionMode(TypographyFeatureGroupKind group)
        => group switch
        {
            TypographyFeatureGroupKind.Capitals => TypographyGroupSelectionMode.Exclusive,
            TypographyFeatureGroupKind.NumeralStyle => TypographyGroupSelectionMode.Exclusive,
            TypographyFeatureGroupKind.NumeralWidth => TypographyGroupSelectionMode.Exclusive,
            TypographyFeatureGroupKind.Fractions => TypographyGroupSelectionMode.Exclusive,
            TypographyFeatureGroupKind.VerticalPosition => TypographyGroupSelectionMode.Exclusive,
            TypographyFeatureGroupKind.EastAsianLanguage => TypographyGroupSelectionMode.Exclusive,
            TypographyFeatureGroupKind.EastAsianWidth => TypographyGroupSelectionMode.Exclusive,
            _ => TypographyGroupSelectionMode.MultiSelect
        };

    public static int GetGroupOrder(TypographyFeatureGroupKind group) => (int)group;

    public static string GetGroupDisplayName(TypographyFeatureGroupKind group)
    {
        string key = group switch
        {
            TypographyFeatureGroupKind.Capitals => "OpenTypeGroupCapitals",
            TypographyFeatureGroupKind.NumeralStyle => "OpenTypeGroupNumeralStyle",
            TypographyFeatureGroupKind.NumeralWidth => "OpenTypeGroupNumeralWidth",
            TypographyFeatureGroupKind.Fractions => "OpenTypeGroupFractions",
            TypographyFeatureGroupKind.VerticalPosition => "OpenTypeGroupVerticalPosition",
            TypographyFeatureGroupKind.Ligatures => "OpenTypeGroupLigatures",
            TypographyFeatureGroupKind.StylisticSets => "OpenTypeGroupStylisticSets",
            TypographyFeatureGroupKind.CharacterVariants => "OpenTypeGroupCharacterVariants",
            TypographyFeatureGroupKind.AlternatesAndSwashes => "OpenTypeGroupAlternates",
            TypographyFeatureGroupKind.EastAsianLanguage => "OpenTypeGroupEastAsianLanguage",
            TypographyFeatureGroupKind.EastAsianWidth => "OpenTypeGroupEastAsianWidth",
            TypographyFeatureGroupKind.EastAsianOther => "OpenTypeGroupEastAsianOther",
            TypographyFeatureGroupKind.Internal => "OpenTypeGroupInternal",
            _ => "OpenTypeGroupOther"
        };

        string localized = Localization.Get(key);
        if (!string.IsNullOrWhiteSpace(localized))
            return localized;

        return group switch
        {
            TypographyFeatureGroupKind.Capitals => "Capitals",
            TypographyFeatureGroupKind.NumeralStyle => "Numeral Style",
            TypographyFeatureGroupKind.NumeralWidth => "Numeral Width",
            TypographyFeatureGroupKind.Fractions => "Fractions",
            TypographyFeatureGroupKind.VerticalPosition => "Numeral Vertical Position",
            TypographyFeatureGroupKind.Ligatures => "Ligatures",
            TypographyFeatureGroupKind.StylisticSets => "Stylistic Sets",
            TypographyFeatureGroupKind.CharacterVariants => "Character Variants",
            TypographyFeatureGroupKind.AlternatesAndSwashes => "Alternates & Forms",
            TypographyFeatureGroupKind.EastAsianLanguage => "East Asian Forms",
            TypographyFeatureGroupKind.EastAsianWidth => "East Asian Width",
            TypographyFeatureGroupKind.EastAsianOther => "East Asian",
            TypographyFeatureGroupKind.Internal => "Internal & Required",
            _ => "Other Features"
        };
    }

    public static string GetFeatureDescription(DWriteTypographyFeatureName feature)
    {
        string tag = DirectWrite.GetTagName((uint)feature);
        if (!string.IsNullOrWhiteSpace(tag))
        {
            string localized = Localization.Get($"OpenTypeDesc_{tag}");
            if (!string.IsNullOrWhiteSpace(localized))
                return localized;

            if (tag.Length == 4 && char.IsDigit(tag[2]) && char.IsDigit(tag[3]))
            {
                if (tag[0] == 'c' && tag[1] == 'v')
                {
                    string cvFmt = Localization.Get("OpenTypeDesc_cv");
                    if (!string.IsNullOrWhiteSpace(cvFmt))
                        return string.Format(cvFmt, tag.Substring(2, 2));
                }
                else if (tag[0] == 's' && tag[1] == 's')
                {
                    string ssFmt = Localization.Get("OpenTypeDesc_ss");
                    if (!string.IsNullOrWhiteSpace(ssFmt))
                        return string.Format(ssFmt, tag.Substring(2, 2));
                }
            }
        }

        return DirectWrite.GetFeatureDescription((uint)feature);
    }

    public static string GetGroupDescription(TypographyFeatureGroupKind group)
    {
        if (group != TypographyFeatureGroupKind.Internal)
            return null;

        string localized = Localization.Get("OpenTypeGroupInternalDescription");
        if (!string.IsNullOrWhiteSpace(localized))
            return localized;

        return "Managed automatically by the text shaping engine. Not intended for end-user control, but can be toggled here for exploration.";
    }
}
