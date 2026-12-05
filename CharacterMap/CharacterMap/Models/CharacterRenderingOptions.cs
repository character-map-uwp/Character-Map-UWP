

namespace CharacterMap.Models;

public record CharacterRenderingOptions
{
    private static DWriteAxisComparer _axisComparer { get; } = new();
    private static IReadOnlyList<DWriteFontAxis> _emptyAxis { get; } = new List<DWriteFontAxis>();

    public CMFontFamily Family { get; init; }
    public CMFontFace Face { get; init; }
    public DWriteFontFace FontFace => ActiveFontFace ?? Face.Face;
    public DWriteFontFace ActiveFontFace { get; init; }
    public float FontSize { get; init; }
    public DWriteTextLayoutAnalysis Analysis { get; init; }
    public IReadOnlyList<TypographyFeatureInfo> Typography { get; init; }
    public DWriteColorRenderOption ColorRenderOption { get; init; } = DWriteColorRenderOption.Default;
    public IReadOnlyList<DWriteFontAxis> Axis { get; init; }

    public bool IsColorRenderingEnabled => ColorRenderOption != DWriteColorRenderOption.Monochrome;

    public TypographyFeatureInfo DefaultTypography => Typography?.FirstOrDefault(t => t is not null && t.Feature != DWriteTypographyFeatureName.None);

    public FaceAnalysisModel FaceAnalysis => field ??= new(Face, false);

    /// <summary>
    /// Typography to pass to DirectText control
    /// </summary>
    public TypographyFeatureInfo DXTypography => Typography?.FirstOrDefault() ?? TypographyFeatureInfo.None;

    private IReadOnlyList<TypographyFeatureInfo> _cachedTypographySource;
    private DWriteTypographyCollection _cachedTypographyCollection;
    public DWriteTypographyCollection TypographyCollection
    {
        get
        {
            if (_cachedTypographyCollection is null || !ReferenceEquals(_cachedTypographySource, Typography))
            {
                _cachedTypographySource = Typography;
                _cachedTypographyCollection = GetTypographyCollection();
            }
            return _cachedTypographyCollection;
        }
    }

    /// <summary>
    /// If set to true, XAML TextBlock is not suitable to render this.
    /// DirectText, FontGlyphs or similar native DWrite renderer should be used.
    /// </summary>
    public bool RequiresNativeRender => Face.PreferNativeRender || HasNonXamlTypography();

    private bool HasNonXamlTypography()
    {
        if (Typography is null || Typography.Count == 0)
            return false;

        foreach (TypographyFeatureInfo f in Typography)
        {
            if (f is null || f.Feature == DWriteTypographyFeatureName.None)
                continue;

            OpenTypeFeatureDescriptor desc = OpenTypeFeatureMetadata.Get(f.Feature);
            if (!desc.IsXamlSupported)
                return true;

            if (f.Parameter > 1 && !TypographySetter.IsXamlIndexedFeature(f.Feature))
                return true;
        }

        return false;
    }

    public static CharacterRenderingOptions CreateDefault(CMFontFamily font)
    {
        return CreateDefault(font.DefaultFace, font);
    }

    public static CharacterRenderingOptions CreateDefault(CMFontFace variant, CMFontFamily fam = null)
    {
        CharacterRenderingOptions options = new(
            variant,
            new() { TypographyFeatureInfo.None },
            64,
            null,
            _emptyAxis)
        {
            Family = fam,
            ActiveFontFace = variant.Face,
        };

        return options;
    }

    public CharacterRenderingOptions(CMFontFace variant, List<TypographyFeatureInfo> typography, float fontSize, DWriteTextLayoutAnalysis analysis, IReadOnlyList<DWriteFontAxis> axis)
    {
        Face = variant;
        Typography = typography;
        FontSize = fontSize;
        Analysis = analysis;
        Axis = axis?.Copy() ?? _emptyAxis;
    }



    public string GetName()
    {
        // Basic Name
        string name = $"{Face.FamilyName} {Face.PreferredName}";

        // Add OpenType features
        List<TypographyFeatureInfo> activeTypo = Typography?.Where(t => t is not null && t.Feature != DWriteTypographyFeatureName.None).ToList();
        if (activeTypo is { Count: > 0 })
            name += $" - {string.Join(", ", activeTypo.Select(t => t.DisplayName))}";

        // Add variable axis
        if (Axis != null && Axis.Where(a => a.Value != a.DefaultValue).ToList() is List<DWriteFontAxis> axis && axis.Count > 0)
        {
            foreach (var a in axis)
                name += $", {a.Label} {a.Value}";
        }

        return name;
    }

    public IReadOnlyList<DevProviderBase> GetDevProviders(Models.Character c) => DevProviderBase.GetProviders(this, c);

    public DWriteTypographyCollection GetTypographyCollection()
    {
        DWriteTypographyCollection t = new();
        if (Typography is not null)
        {
            foreach (TypographyFeatureInfo f in Typography)
            {
                if (f is not null && f.Feature != DWriteTypographyFeatureName.None)
                    t.AddFeature(f.Feature, f.Parameter);
            }
        }
        return t;
    }

    public bool IsCompareMatch(CharacterRenderingOptions o)
    {
        return object.ReferenceEquals(this, o) ||
            (o.Face == this.Face
                && AreSameTypography()
                && AreSameAxis());

        bool AreSameTypography()
        {
            List<TypographyFeatureInfo> a = this.Typography?.Where(t => t is not null && t.Feature != DWriteTypographyFeatureName.None).ToList() ?? [];
            List<TypographyFeatureInfo> b = o.Typography?.Where(t => t is not null && t.Feature != DWriteTypographyFeatureName.None).ToList() ?? [];
            if (a.Count != b.Count)
                return false;

            for (int i = 0; i < a.Count; i++)
            {
                if (!a[i].Equals(b[i]))
                    return false;
            }
            return true;
        }

        bool AreSameAxis()
        {
            if ((o.Axis == this.Axis)
                || (o.Axis.Count == 0 && this.Axis.Count == 0))
                return true;

            if (o.Axis.Count != this.Axis.Count)
                return false;

            bool same = true;
            for (int i = 0; i < o.Axis.Count; i++)
            {
                var a = o.Axis[i];
                var b = this.Axis[i];

                //if (a != b)
                if (_axisComparer.Equals(a, b) is false)
                {
                    same = false;
                    break;
                }
            }

            // TODO: this is borked
            return same;
        }
    }
}

public class DWriteAxisComparer : IEqualityComparer<DWriteFontAxis>
{
    public bool Equals(DWriteFontAxis x, DWriteFontAxis y)
    {
        return x.Tag == y.Tag &&
               x.Value == y.Value;
    }

    public int GetHashCode(DWriteFontAxis obj)
    {
        int hash = 269;
        hash = (hash * 47) + obj.Tag.GetHashCode();
        hash = (hash * 47) + obj.Value.GetHashCode();
        hash = (hash * 47) + obj.Label.GetHashCode();
        return hash;
    }
}