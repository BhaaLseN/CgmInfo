using Avalonia.Media;

namespace CgmInfoGui.Visuals;

public sealed record class EdgeAttributeBundle : LineAttributeBundle
{
    // METAFILE DEFAULTS [ISO/IEC 8632-1 8]
    public bool EdgeVisible { get; init; } = false;

    internal EdgeAttributeBundle() : base(
        // METAFILE DEFAULTS [ISO/IEC 8632-1 8]
        Type: 1,
        Width: 1.0d,
        LineCap: 1,
        DashCap: 1,
        LineJoin: 1,
        MiterLimit: 32767.0d,
        // "device-dependant foreground color"
        Color: VisualBase.GetForegroundColor()
    )
    { }

    public override IPen? GetPen(IColorTransform colorTransform)
    {
        if (!EdgeVisible)
            return null;

        return base.GetPen(colorTransform);
    }
}
