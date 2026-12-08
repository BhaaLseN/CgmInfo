using Avalonia.Media;
using CgmInfo.Commands.Enums;
using CgmInfo.Utilities;
using CgmTextAlignment = CgmInfo.Commands.Attributes.TextAlignment;

namespace CgmInfoGui.Visuals;

public sealed record class TextAttributeBundle(
    double CharacterExpansionFactor,
    double CharacterSpacing,
    double CharacterHeight,
    MetafileMatrix CharacterOrientation,
    Color TextColor,
    CgmTextAlignment TextAlignment,
    TextPathType TextPath,
    int FontIndex,
    string[] FontList
)
{
    internal TextAttributeBundle() : this(
        // METAFILE DEFAULTS [ISO/IEC 8632-1 8]
        CharacterExpansionFactor: 1.0f,
        CharacterSpacing: 0.0f,
        TextAlignment: new CgmTextAlignment(HorizontalTextAlignment.Normal, VerticalTextAlignment.Normal, 0.0, 0.0),
        FontIndex: 1,
        FontList: [FallbackFont],
        TextPath: TextPathType.Right,
        // technically, those are wrong (because they depend on the file configuration); but good enough for now.
        TextColor: Colors.Black,
        CharacterHeight: 12f,
        CharacterOrientation: new(1, 0, 0, 1, 0, 0) // identity matrix
    )
    { }

    public static readonly string FallbackFont = "Arial";
    public string Font
    {
        get
        {
            // TEXT FONT INDEX starts at index 1 [ISO/IEC 8632-1 7.3.13]
            int fontIndex = FontIndex - 1;
            if (FontList != null && fontIndex >= 0 && fontIndex < FontList.Length)
                return FontList[fontIndex];
            return FallbackFont;
        }
    }

    public FontFamily GetFontFamily()
    {
        // unsupported font families automatically fall back to something that the system has
        return new FontFamily(Font);
    }
    public double GetFontSize()
    {
        // FIXME: this is wrong, character height is base to cap, while font size is
        //        from one base to another (including ascenders and descenders).
        return CharacterHeight / CharacterHeightToFontSize;
    }
    // 0.716 is an approximation using Arial.
    internal const double CharacterHeightToFontSize = 0.716;
}
