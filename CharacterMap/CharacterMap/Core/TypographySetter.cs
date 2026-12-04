using Windows.UI.Xaml;
using Windows.UI.Xaml.Core.Direct;

namespace CharacterMap.Core;

public partial class TypographySetter
{
    public static void SetTypography(IXamlDirectObject o, DWriteTypographyFeatureName f, XamlDirect _xamlDirect)
    {
        if (f == DWriteTypographyFeatureName.None)
            SetTypography(o, (IReadOnlyList<DWriteTypographyFeature>)[], _xamlDirect);
        else
            SetTypography(o, [new DWriteTypographyFeature { Name = f, Parameter = 1u }], _xamlDirect);
    }

    public static void SetTypography(IXamlDirectObject o, DWriteTypographyCollection collection, XamlDirect _xamlDirect)
    {
        if (collection is null || collection.FeatureCount == 0)
            SetTypography(o, (IReadOnlyList<DWriteTypographyFeature>)[], _xamlDirect);
        else
            SetTypography(o, collection.Features, _xamlDirect);
    }

    public static void SetTypography(IXamlDirectObject o, IReadOnlyList<TypographyFeatureInfo> features, XamlDirect _xamlDirect)
    {
        if (features is null || features.Count == 0)
        {
            SetTypography(o, (IReadOnlyList<DWriteTypographyFeature>)[], _xamlDirect);
            return;
        }

        List<DWriteTypographyFeature> list = new(features.Count);
        foreach (TypographyFeatureInfo f in features)
        {
            if (f is not null && f.Feature != DWriteTypographyFeatureName.None)
                list.Add(new() { Name = f.Feature, Parameter = f.Parameter });
        }

        SetTypography(o, list, _xamlDirect);
    }

    public static void SetTypography(IXamlDirectObject o, IReadOnlyList<DWriteTypographyFeature> features, XamlDirect _xamlDirect)
    {
        void Set(XamlPropertyIndex index, bool value) => _xamlDirect.SetBooleanProperty(o, index, value);
        void SetE(XamlPropertyIndex index, uint e) => _xamlDirect.SetEnumProperty(o, index, e);
        void SetI(XamlPropertyIndex index, int val) => _xamlDirect.SetInt32Property(o, index, val);

        // 1. Reset all XAML Typography properties to their OpenType / XAML defaults
        Set(XamlPropertyIndex.Typography_CapitalSpacing, false);
        Set(XamlPropertyIndex.Typography_Kerning, true);
        SetI(XamlPropertyIndex.Typography_StandardSwashes, 0);
        SetI(XamlPropertyIndex.Typography_ContextualSwashes, 0);
        SetI(XamlPropertyIndex.Typography_AnnotationAlternates, 0);
        SetI(XamlPropertyIndex.Typography_StylisticAlternates, 0);
        Set(XamlPropertyIndex.Typography_ContextualAlternates, true);
        Set(XamlPropertyIndex.Typography_MathematicalGreek, false);
        Set(XamlPropertyIndex.Typography_HistoricalForms, false);
        Set(XamlPropertyIndex.Typography_CaseSensitiveForms, false);
        Set(XamlPropertyIndex.Typography_EastAsianExpertForms, false);
        Set(XamlPropertyIndex.Typography_SlashedZero, false);
        Set(XamlPropertyIndex.Typography_StandardLigatures, true);
        Set(XamlPropertyIndex.Typography_ContextualLigatures, true);
        Set(XamlPropertyIndex.Typography_HistoricalLigatures, false);
        Set(XamlPropertyIndex.Typography_DiscretionaryLigatures, false);

        SetE(XamlPropertyIndex.Typography_Capitals, (uint)FontCapitals.Normal);
        SetE(XamlPropertyIndex.Typography_Fraction, (uint)FontFraction.Normal);
        SetE(XamlPropertyIndex.Typography_NumeralAlignment, (uint)FontNumeralAlignment.Normal);
        SetE(XamlPropertyIndex.Typography_NumeralStyle, (uint)FontNumeralStyle.Normal);
        SetE(XamlPropertyIndex.Typography_Variants, (uint)FontVariants.Normal);
        SetE(XamlPropertyIndex.Typography_EastAsianLanguage, (uint)FontEastAsianLanguage.Normal);
        SetE(XamlPropertyIndex.Typography_EastAsianWidths, (uint)FontEastAsianWidths.Normal);

        Set(XamlPropertyIndex.Typography_StylisticSet1, false);
        Set(XamlPropertyIndex.Typography_StylisticSet2, false);
        Set(XamlPropertyIndex.Typography_StylisticSet3, false);
        Set(XamlPropertyIndex.Typography_StylisticSet4, false);
        Set(XamlPropertyIndex.Typography_StylisticSet5, false);
        Set(XamlPropertyIndex.Typography_StylisticSet6, false);
        Set(XamlPropertyIndex.Typography_StylisticSet7, false);
        Set(XamlPropertyIndex.Typography_StylisticSet8, false);
        Set(XamlPropertyIndex.Typography_StylisticSet9, false);
        Set(XamlPropertyIndex.Typography_StylisticSet10, false);
        Set(XamlPropertyIndex.Typography_StylisticSet11, false);
        Set(XamlPropertyIndex.Typography_StylisticSet12, false);
        Set(XamlPropertyIndex.Typography_StylisticSet13, false);
        Set(XamlPropertyIndex.Typography_StylisticSet14, false);
        Set(XamlPropertyIndex.Typography_StylisticSet15, false);
        Set(XamlPropertyIndex.Typography_StylisticSet16, false);
        Set(XamlPropertyIndex.Typography_StylisticSet17, false);
        Set(XamlPropertyIndex.Typography_StylisticSet18, false);
        Set(XamlPropertyIndex.Typography_StylisticSet19, false);
        Set(XamlPropertyIndex.Typography_StylisticSet20, false);

        if (features is null || features.Count == 0)
            return;

        // 2. Cumulatively apply all active feature overrides
        foreach (DWriteTypographyFeature item in features)
        {
            DWriteTypographyFeatureName f = item.Name;
            bool enabled = item.Parameter != 0;
            int paramInt = (int)item.Parameter;

            switch (f)
            {
                case DWriteTypographyFeatureName.CapitalSpacing:
                    Set(XamlPropertyIndex.Typography_CapitalSpacing, enabled);
                    break;
                case DWriteTypographyFeatureName.Kerning:
                    Set(XamlPropertyIndex.Typography_Kerning, enabled);
                    break;
                case DWriteTypographyFeatureName.Swash:
                    SetI(XamlPropertyIndex.Typography_StandardSwashes, paramInt);
                    break;
                case DWriteTypographyFeatureName.ContextualSwash:
                    SetI(XamlPropertyIndex.Typography_ContextualSwashes, paramInt);
                    break;
                case DWriteTypographyFeatureName.AlternateAnnotationForms:
                    SetI(XamlPropertyIndex.Typography_AnnotationAlternates, paramInt);
                    break;
                case DWriteTypographyFeatureName.StylisticAlternates:
                    SetI(XamlPropertyIndex.Typography_StylisticAlternates, paramInt);
                    break;
                case DWriteTypographyFeatureName.ContextualAlternates:
                    Set(XamlPropertyIndex.Typography_ContextualAlternates, enabled);
                    break;
                case DWriteTypographyFeatureName.MathematicalGreek:
                    Set(XamlPropertyIndex.Typography_MathematicalGreek, enabled);
                    break;
                case DWriteTypographyFeatureName.HistoricalForms:
                    Set(XamlPropertyIndex.Typography_HistoricalForms, enabled);
                    break;
                case DWriteTypographyFeatureName.CaseSensitiveForms:
                    Set(XamlPropertyIndex.Typography_CaseSensitiveForms, enabled);
                    break;
                case DWriteTypographyFeatureName.ExpertForms:
                    Set(XamlPropertyIndex.Typography_EastAsianExpertForms, enabled);
                    break;
                case DWriteTypographyFeatureName.SlashedZero:
                    Set(XamlPropertyIndex.Typography_SlashedZero, enabled);
                    break;

                // Ligatures
                case DWriteTypographyFeatureName.StandardLigatures:
                    Set(XamlPropertyIndex.Typography_StandardLigatures, enabled);
                    break;
                case DWriteTypographyFeatureName.ContextualLigatures:
                    Set(XamlPropertyIndex.Typography_ContextualLigatures, enabled);
                    break;
                case DWriteTypographyFeatureName.HistoricalLigatures:
                    Set(XamlPropertyIndex.Typography_HistoricalLigatures, enabled);
                    break;
                case DWriteTypographyFeatureName.DiscretionaryLigatures:
                    Set(XamlPropertyIndex.Typography_DiscretionaryLigatures, enabled);
                    break;

                // Capitals
                case DWriteTypographyFeatureName.SmallCapitals when enabled:
                    SetE(XamlPropertyIndex.Typography_Capitals, (uint)FontCapitals.SmallCaps);
                    break;
                case DWriteTypographyFeatureName.SmallCapitalsFromCapitals when enabled:
                    SetE(XamlPropertyIndex.Typography_Capitals, (uint)FontCapitals.AllSmallCaps);
                    break;
                case DWriteTypographyFeatureName.PetiteCapitals when enabled:
                    SetE(XamlPropertyIndex.Typography_Capitals, (uint)FontCapitals.PetiteCaps);
                    break;
                case DWriteTypographyFeatureName.PetiteCapitalsFromCapitals when enabled:
                    SetE(XamlPropertyIndex.Typography_Capitals, (uint)FontCapitals.AllPetiteCaps);
                    break;
                case DWriteTypographyFeatureName.Titling when enabled:
                    SetE(XamlPropertyIndex.Typography_Capitals, (uint)FontCapitals.Titling);
                    break;
                case DWriteTypographyFeatureName.Unicase when enabled:
                    SetE(XamlPropertyIndex.Typography_Capitals, (uint)FontCapitals.Unicase);
                    break;

                // Fractions
                case DWriteTypographyFeatureName.Fractions when enabled:
                    SetE(XamlPropertyIndex.Typography_Fraction, (uint)FontFraction.Slashed);
                    break;
                case DWriteTypographyFeatureName.AlternativeFractions when enabled:
                    SetE(XamlPropertyIndex.Typography_Fraction, (uint)FontFraction.Stacked);
                    break;

                // Numeral Alignment
                case DWriteTypographyFeatureName.ProportionalFigures when enabled:
                    SetE(XamlPropertyIndex.Typography_NumeralAlignment, (uint)FontNumeralAlignment.Proportional);
                    break;
                case DWriteTypographyFeatureName.TabularFigures when enabled:
                    SetE(XamlPropertyIndex.Typography_NumeralAlignment, (uint)FontNumeralAlignment.Tabular);
                    break;

                // Numeral Style
                case DWriteTypographyFeatureName.OldStyleFigures when enabled:
                    SetE(XamlPropertyIndex.Typography_NumeralStyle, (uint)FontNumeralStyle.OldStyle);
                    break;
                case DWriteTypographyFeatureName.LiningFigures when enabled:
                    SetE(XamlPropertyIndex.Typography_NumeralStyle, (uint)FontNumeralStyle.Lining);
                    break;

                // Variants
                case DWriteTypographyFeatureName.Ordinals when enabled:
                    SetE(XamlPropertyIndex.Typography_Variants, (uint)FontVariants.Ordinal);
                    break;
                case DWriteTypographyFeatureName.Superscript when enabled:
                    SetE(XamlPropertyIndex.Typography_Variants, (uint)FontVariants.Superscript);
                    break;
                case DWriteTypographyFeatureName.Subscript when enabled:
                    SetE(XamlPropertyIndex.Typography_Variants, (uint)FontVariants.Subscript);
                    break;
                case DWriteTypographyFeatureName.RubyNotationForms when enabled:
                    SetE(XamlPropertyIndex.Typography_Variants, (uint)FontVariants.Ruby);
                    break;
                case DWriteTypographyFeatureName.ScientificInferiors when enabled:
                    SetE(XamlPropertyIndex.Typography_Variants, (uint)FontVariants.Inferior);
                    break;

                // East Asian Language
                case DWriteTypographyFeatureName.Jis78Forms when enabled:
                    SetE(XamlPropertyIndex.Typography_EastAsianLanguage, (uint)FontEastAsianLanguage.Jis78);
                    break;
                case DWriteTypographyFeatureName.Jis83Forms when enabled:
                    SetE(XamlPropertyIndex.Typography_EastAsianLanguage, (uint)FontEastAsianLanguage.Jis83);
                    break;
                case DWriteTypographyFeatureName.Jis90Forms when enabled:
                    SetE(XamlPropertyIndex.Typography_EastAsianLanguage, (uint)FontEastAsianLanguage.Jis90);
                    break;
                case DWriteTypographyFeatureName.Jis04Forms when enabled:
                    SetE(XamlPropertyIndex.Typography_EastAsianLanguage, (uint)FontEastAsianLanguage.Jis04);
                    break;
                case DWriteTypographyFeatureName.NlcKanjiForms when enabled:
                    SetE(XamlPropertyIndex.Typography_EastAsianLanguage, (uint)FontEastAsianLanguage.NlcKanji);
                    break;
                case DWriteTypographyFeatureName.HojoKanjiForms when enabled:
                    SetE(XamlPropertyIndex.Typography_EastAsianLanguage, (uint)FontEastAsianLanguage.HojoKanji);
                    break;
                case DWriteTypographyFeatureName.SimplifiedForms when enabled:
                    SetE(XamlPropertyIndex.Typography_EastAsianLanguage, (uint)FontEastAsianLanguage.Simplified);
                    break;
                case DWriteTypographyFeatureName.TraditionalForms when enabled:
                    SetE(XamlPropertyIndex.Typography_EastAsianLanguage, (uint)FontEastAsianLanguage.Traditional);
                    break;
                case DWriteTypographyFeatureName.TraditionalNameForms when enabled:
                    SetE(XamlPropertyIndex.Typography_EastAsianLanguage, (uint)FontEastAsianLanguage.TraditionalNames);
                    break;

                // East Asian Widths
                case DWriteTypographyFeatureName.FullWidth when enabled:
                    SetE(XamlPropertyIndex.Typography_EastAsianWidths, (uint)FontEastAsianWidths.Full);
                    break;
                case DWriteTypographyFeatureName.HalfWidth when enabled:
                    SetE(XamlPropertyIndex.Typography_EastAsianWidths, (uint)FontEastAsianWidths.Half);
                    break;
                case DWriteTypographyFeatureName.ProportionalWidths when enabled:
                    SetE(XamlPropertyIndex.Typography_EastAsianWidths, (uint)FontEastAsianWidths.Proportional);
                    break;
                case DWriteTypographyFeatureName.ThirdWidths when enabled:
                    SetE(XamlPropertyIndex.Typography_EastAsianWidths, (uint)FontEastAsianWidths.Third);
                    break;
                case DWriteTypographyFeatureName.QuarterWidths when enabled:
                    SetE(XamlPropertyIndex.Typography_EastAsianWidths, (uint)FontEastAsianWidths.Quarter);
                    break;

                // Stylistic Sets
                case DWriteTypographyFeatureName.StylisticSet1: Set(XamlPropertyIndex.Typography_StylisticSet1, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet2: Set(XamlPropertyIndex.Typography_StylisticSet2, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet3: Set(XamlPropertyIndex.Typography_StylisticSet3, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet4: Set(XamlPropertyIndex.Typography_StylisticSet4, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet5: Set(XamlPropertyIndex.Typography_StylisticSet5, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet6: Set(XamlPropertyIndex.Typography_StylisticSet6, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet7: Set(XamlPropertyIndex.Typography_StylisticSet7, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet8: Set(XamlPropertyIndex.Typography_StylisticSet8, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet9: Set(XamlPropertyIndex.Typography_StylisticSet9, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet10: Set(XamlPropertyIndex.Typography_StylisticSet10, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet11: Set(XamlPropertyIndex.Typography_StylisticSet11, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet12: Set(XamlPropertyIndex.Typography_StylisticSet12, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet13: Set(XamlPropertyIndex.Typography_StylisticSet13, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet14: Set(XamlPropertyIndex.Typography_StylisticSet14, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet15: Set(XamlPropertyIndex.Typography_StylisticSet15, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet16: Set(XamlPropertyIndex.Typography_StylisticSet16, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet17: Set(XamlPropertyIndex.Typography_StylisticSet17, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet18: Set(XamlPropertyIndex.Typography_StylisticSet18, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet19: Set(XamlPropertyIndex.Typography_StylisticSet19, enabled); break;
                case DWriteTypographyFeatureName.StylisticSet20: Set(XamlPropertyIndex.Typography_StylisticSet20, enabled); break;
            }
        }
    }
}


public partial class TypographySetter
{
    private static HashSet<DWriteTypographyFeatureName> _supportedSingleGlyphFeatures { get; } =
    [
        DWriteTypographyFeatureName.None,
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
        DWriteTypographyFeatureName.StylisticSet20,
        DWriteTypographyFeatureName.MathematicalGreek,
        DWriteTypographyFeatureName.HistoricalForms,
        DWriteTypographyFeatureName.CaseSensitiveForms,
        DWriteTypographyFeatureName.ExpertForms,
        DWriteTypographyFeatureName.SlashedZero,
        DWriteTypographyFeatureName.SmallCapitals,
        DWriteTypographyFeatureName.SmallCapitalsFromCapitals,
        DWriteTypographyFeatureName.PetiteCapitals,
        DWriteTypographyFeatureName.PetiteCapitalsFromCapitals,
        DWriteTypographyFeatureName.Titling,
        DWriteTypographyFeatureName.Unicase,
        DWriteTypographyFeatureName.OldStyleFigures,
        DWriteTypographyFeatureName.LiningFigures,
        DWriteTypographyFeatureName.Ordinals,
        DWriteTypographyFeatureName.Superscript,
        DWriteTypographyFeatureName.Subscript,
        DWriteTypographyFeatureName.RubyNotationForms,
        DWriteTypographyFeatureName.ScientificInferiors,
        DWriteTypographyFeatureName.Swash,
        DWriteTypographyFeatureName.ContextualSwash,
        DWriteTypographyFeatureName.AlternateAnnotationForms,
        DWriteTypographyFeatureName.StylisticAlternates
    ];

    public static bool IsXamlSingleGlyphSupported(DWriteTypographyFeatureName feature)
        => _supportedSingleGlyphFeatures.Contains(feature);

    public static bool IsXamlIndexedFeature(DWriteTypographyFeatureName feature)
        => feature is DWriteTypographyFeatureName.Swash
            or DWriteTypographyFeatureName.ContextualSwash
            or DWriteTypographyFeatureName.AlternateAnnotationForms
            or DWriteTypographyFeatureName.StylisticAlternates;
}
