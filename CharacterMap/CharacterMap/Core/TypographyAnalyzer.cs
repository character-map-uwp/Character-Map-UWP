using CharacterMap.Models;
using CharacterMap.ViewModels;

namespace CharacterMap.Core;

public static class TypographyAnalyzer
{
    public static List<TypographyFeatureInfo> GetSupportedTypographyFeatures(CMFontFace variant)
    {
        IReadOnlyDictionary<uint, uint> features = DirectWrite.GetSupportedTypography(variant.Face);

        if (features is null || features.Count == 0)
            return [];

        List<TypographyFeatureInfo> list = features
            .Select(kvp => new TypographyFeatureInfo((DWriteTypographyFeatureName)kvp.Key, maxParameter: kvp.Value))
            .OrderBy(f => f.DisplayName)
            .ToList();
        return list;
    }

    public static List<LigatureGroup> GetLigatures(CMFontFace fontFace)
    {
        IReadOnlyList<DWriteLigatureFeature> rawFeatures = DirectWrite.GetLigatures(fontFace.Face);
        if (rawFeatures is null || rawFeatures.Count == 0)
            return [];

        List<LigatureGroup> groups = [];
        Dictionary<ushort, LigatureComponent> componentCache = [];

        LigatureComponent GetOrCreateComponent(ushort compGlyphId)
        {
            if (componentCache.TryGetValue(compGlyphId, out LigatureComponent cached))
                return cached;

            bool hasChar = fontFace.TryGetCharacterForGlyph(compGlyphId, out Character mappedChar);
            string ch = hasChar ? mappedChar.Char : null;
            uint? uniIndex = hasChar ? mappedChar.UnicodeIndex : null;

            LigatureComponent comp = new(compGlyphId, ch, uniIndex, null, fontFace);
            componentCache[compGlyphId] = comp;
            return comp;
        }

        foreach (DWriteLigatureFeature rawFeature in rawFeatures)
        {
            string tag = DirectWrite.GetFeatureTag(rawFeature.FeatureTag);
            string title = string.IsNullOrEmpty(rawFeature.FeatureName) || rawFeature.FeatureName == tag ? tag : $"{rawFeature.FeatureName} ({tag})";
            DWriteTypographyFeatureName feature = (DWriteTypographyFeatureName)rawFeature.FeatureTag;
            List<LigatureModel> ligatures = new(rawFeature.Ligatures.Count);

            foreach (DWriteLigature rawLig in rawFeature.Ligatures)
            {
                List<LigatureComponent> components = new(rawLig.ComponentGlyphs.Count);
                foreach (ushort compGlyphId in rawLig.ComponentGlyphs)
                    components.Add(GetOrCreateComponent(compGlyphId));

                fontFace.TryGetCharacterForGlyph((ushort)rawLig.LigatureGlyph, out Character ligChar);
                ligatures.Add(new(rawLig.LigatureGlyph, components, feature, null, fontFace, ligChar));
            }

            if (ligatures.Count > 0)
                groups.Add(new(title, tag, rawFeature.FeatureName, feature, ligatures));
        }

        return groups;
    }

    public static List<OpenTypeFeatureGroup> GetOpenTypeFeatures(FaceAnalysisModel model)
    {
        if (model?.Face is null)
            return [];

        // Accessing model.Analysis.OpenTypeFeatures triggers the on-demand GSUB parsing
        IReadOnlyList<DWriteOpenTypeFeatureGroup> rawFeatures = model.Analysis.OpenTypeFeatures;
        if (rawFeatures is null || rawFeatures.Count == 0)
            return [];

        CMFontFace fontFace = model.Face;
        List<OpenTypeFeatureGroup> groups = [];
        OpenTypeFeatureGroup aaltGroup = null;
        Dictionary<ushort, OpenTypeGlyphInfo> glyphCache = [];

        OpenTypeGlyphInfo GetOrCreateGlyphInfo(ushort glyphId)
        {
            if (glyphCache.TryGetValue(glyphId, out OpenTypeGlyphInfo cached))
                return cached;

            bool hasChar = fontFace.TryGetCharacterForGlyph(glyphId, out Character mappedChar);
            string ch = hasChar ? mappedChar.Char : null;
            uint? uniIndex = hasChar ? mappedChar.UnicodeIndex : null;

            OpenTypeGlyphInfo info = new(glyphId, ch, uniIndex, null, model);
            glyphCache[glyphId] = info;
            return info;
        }

        foreach (DWriteOpenTypeFeatureGroup rawGroup in rawFeatures)
        {
            string tag = rawGroup.Tag;
            string title = string.IsNullOrEmpty(rawGroup.FeatureName) || rawGroup.FeatureName == tag
                ? tag
                : $"{rawGroup.FeatureName} ({tag})";
            DWriteTypographyFeatureName feature = (DWriteTypographyFeatureName)rawGroup.FeatureTag;

            List<OpenTypeSubstitutionModel> substitutions = new(rawGroup.Substitutions.Count);

            foreach (DWriteOpenTypeSubstitution rawSub in rawGroup.Substitutions)
            {
                if (rawSub.InputSequence is { Count: > 1 } || rawSub.TargetSequence is { Count: > 1 })
                {
                    List<OpenTypeGlyphInfo> inSeq = [];
                    if (rawSub.InputSequence is not null)
                    {
                        foreach (ushort g in rawSub.InputSequence)
                            inSeq.Add(GetOrCreateGlyphInfo(g));
                    }
                    else
                        inSeq.Add(GetOrCreateGlyphInfo(rawSub.InputGlyph));

                    List<OpenTypeGlyphInfo> targetSeq = [];
                    if (rawSub.TargetSequence is not null)
                    {
                        foreach (ushort g in rawSub.TargetSequence)
                            targetSeq.Add(GetOrCreateGlyphInfo(g));
                    }
                    else
                        targetSeq.Add(GetOrCreateGlyphInfo(rawSub.TargetGlyph));

                    substitutions.Add(new(inSeq, targetSeq, feature, tag));
                }
                else
                {
                    OpenTypeGlyphInfo inGlyph = GetOrCreateGlyphInfo(rawSub.InputGlyph);
                    OpenTypeGlyphInfo targetGlyph = GetOrCreateGlyphInfo(rawSub.TargetGlyph);
                    substitutions.Add(new(inGlyph, targetGlyph, feature, tag));
                }
            }

            if (substitutions.Count > 0)
            {
                OpenTypeFeatureGroup group = new(title, tag, rawGroup.FeatureName, rawGroup.Description, feature, substitutions);
                if (string.Equals(tag, "aalt", StringComparison.OrdinalIgnoreCase))
                    aaltGroup = group;
                else
                    groups.Add(group);
            }
        }

        if (aaltGroup is not null)
            groups.Add(aaltGroup);

        return groups;
    }

    /// <summary>
    /// Returns a list of Typographic Variations for a character supported by the font,
    /// including whether the variation glyph is mapped to a character in the font face.
    /// </summary>
    public static List<TypographyVariation> GetCharacterVariations(CMFontFace fontFace, Character character)
    {
        List<TypographyVariation> supported = [TypographyVariation.None];

        if (fontFace.HasXamlTypographyFeatures)
        {
            int baseGlyphIndex = character is GlyphCharacter gc
                ? (int)gc.GlyphIndex
                : fontFace.Face.GetGlyphIndice(character.UnicodeIndex);

            NativeInterop interop = Utils.GetInterop();
            List<DWriteTypographyFeatureName> featuresToCheck = fontFace.XamlTypographyFeatures
                .Where(f => f != TypographyFeatureInfo.None)
                .Select(f => f.Feature)
                .ToList();

            IReadOnlyList<DWriteTypographyFeatureName> supportedFeatures = DirectWrite.GetSupportedTypographicFeatures(
                fontFace.Face, character.Char, featuresToCheck);

            foreach (DWriteTypographyFeatureName featureTag in supportedFeatures)
            {
                TypographyFeatureInfo feature = fontFace.XamlTypographyFeatures.FirstOrDefault(f => f.Feature == featureTag);
                if (feature is null)
                    continue;

                TypographyVariation variation = new() { Feature = feature };

                int variantGlyphIndex = interop.GetTypographicGlyph(fontFace.Face, character.Char, feature.Feature);

                if (variantGlyphIndex > 0 && variantGlyphIndex != baseGlyphIndex)
                {
                    if (fontFace.TryGetCharacterForGlyph(variantGlyphIndex, out Character mappedChar)
                        && mappedChar.UnicodeIndex != character.UnicodeIndex)
                        variation.FaceCharacterMapping = (int)mappedChar.UnicodeIndex;
                }

                supported.Add(variation);
            }
        }

        return supported;
    }

    /// <summary>
    /// Returns a list of Typographic Variants for a character supported by the font.
    /// </summary>
    public static List<TypographyFeatureInfo> GetCharacterVariants(CMFontFace font, Models.Character character)
    {
        List<TypographyFeatureInfo> supported = [TypographyFeatureInfo.None];

        if (font.HasXamlTypographyFeatures)
        {
            List<DWriteTypographyFeatureName> featuresToCheck = font.XamlTypographyFeatures
                .Where(f => f != TypographyFeatureInfo.None)
                .Select(f => f.Feature)
                .ToList();

            IReadOnlyList<DWriteTypographyFeatureName> supportedFeatures = DirectWrite.GetSupportedTypographicFeatures(
                font.Face, character.Char, featuresToCheck);

            foreach (DWriteTypographyFeatureName featureTag in supportedFeatures)
            {
                if (font.XamlTypographyFeatures.FirstOrDefault(f => f.Feature == featureTag) is { } feature)
                    supported.Add(feature);
            }
        }

        return supported;
    }

    /// <summary>
    /// Creates a FontAnalysis object for a FontVariant and ensures the custom
    /// search map for the font is loaded
    /// </summary>
    /// <param name="model"></param>
    /// <returns></returns>
    public static FontAnalysis Analyze(FaceAnalysisModel model, bool loadGlyphNames = true)
    {
        FontAnalysis analysis = new (model.Face.Face);
        analysis.ResetVariableAxis();
        if (loadGlyphNames && analysis.HasGlyphNames)
            PrepareSearchMap(model, analysis.GlyphNameMappings);
        return analysis;
    }

    public static FontAnalysis QuickAnalyze(CMFontFace fontFace)
    {
        return new(fontFace.Face);
    }

    public static void PrepareSearchMap(FaceAnalysisModel model, FontAnalysis a)
    {
        if (model.SearchMap is null && a.HasGlyphNames)
            PrepareSearchMap(model, a.GlyphNameMappings);
    }

    private static void PrepareSearchMap(FaceAnalysisModel model, IReadOnlyDictionary<int, string> names)
    {
        if (model.SearchMap == null)
        {
            uint[] uni = model.Face.GetGlyphUnicodeIndexes();
            int[] gly = model.Face.Face.GetGlyphIndices(uni);
            IReadOnlyList<Character> chars = model.Face.GetCharacters();
            Dictionary<Character, string> map = new();

            for (int i = 0; i < chars.Count; i++)
            {
                Character c = chars[i];
                if (names.TryGetValue(gly[i], out string mapping) && !string.IsNullOrEmpty(mapping))
                    map.Add(c, mapping);
            }

            model.SearchMap = map;
        }
    }
}
