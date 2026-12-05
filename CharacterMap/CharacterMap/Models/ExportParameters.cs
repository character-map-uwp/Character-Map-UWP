using Windows.UI.Xaml;

namespace CharacterMap.Models;

[DependencyProperty<TypographyFeatureInfo>("Typography")]
[DependencyProperty<DWriteTypographyCollection>("TypographyCollection")]
[DependencyProperty<ExportStyle>("Style", ExportStyle.Black)]
[DependencyProperty<GlyphImageFormat>("PreferredColorStyle", GlyphImageFormat.None)]
public partial class ExportParameters : DependencyObject
{
    public Character Character { get; set; }

    public ExportParameters With(Character c)
    {
        return new ExportParameters()
        {
            Character = c,
            Typography = this.Typography,
            TypographyCollection = this.TypographyCollection,
            Style = this.Style,
            PreferredColorStyle = this.PreferredColorStyle
        };
    }
}
