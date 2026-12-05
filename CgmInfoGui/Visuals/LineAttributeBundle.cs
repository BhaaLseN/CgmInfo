using System;
using System.Collections.Generic;
using Avalonia.Media;

namespace CgmInfoGui.Visuals;

public record class LineAttributeBundle(
    Color Color,
    double Width,
    int Type,
    int DashCap,
    int LineCap,
    int LineJoin,
    double MiterLimit
)
{
    internal LineAttributeBundle() : this(
        // METAFILE DEFAULTS [ISO/IEC 8632-1 8]
        Type: 1,
        DashCap: 1,
        LineCap: 1,
        LineJoin: 1,
        MiterLimit: 32767.0d,
        Width: 1.0d,
        // "device-dependant foreground color"
        Color: VisualBase.GetForegroundColor()
    )
    { }

    private static readonly DashStyle StitchLine = new([10d, 10d], 0d);
    private static readonly DashStyle ChainLine = new([20d, 5d, 5d, 5d], 0d);
    private static readonly DashStyle CenterLine = new([40d, 5d, 10d, 5d], 0d);
    private static readonly DashStyle HiddenLine = new([10d, 5d], 0d);
    private static readonly DashStyle PhantomLine = new([40d, 2.5d, 10d, 2.5d, 10d, 2.5d], 0d);
    private static readonly Dictionary<int, Action<Pen>> DashStyleModifications = new()
    {
        { 2, pen => pen.DashStyle = DashStyle.Dash },
        { 3, pen => pen.DashStyle = DashStyle.Dot },
        { 4, pen => pen.DashStyle = DashStyle.DashDot },
        { 5, pen => pen.DashStyle = DashStyle.DashDotDot },
        { 9, pen => pen.DashStyle = StitchLine },
        { 10, pen => pen.DashStyle = ChainLine },
        { 11, pen => pen.DashStyle = CenterLine },
        { 12, pen => pen.DashStyle = HiddenLine },
        { 13, pen => pen.DashStyle = PhantomLine },
    };

    private static readonly Dictionary<int, Action<Pen>> LineCapModifications = new()
    {
        { 3, pen => pen.LineCap = PenLineCap.Round },
        { 4, pen => pen.LineCap = PenLineCap.Square },
        //{ 5, pen => pen.LineCap = PenLineCap.Triangle }, // FIXME: no built-in triangle cap
    };

    private static readonly Dictionary<int, Action<Pen>> DashCapModifications = new()
    {
        //{ 3, pen => pen.DashCap = pen.StartLineCap }, // FIXME: no dash cap support
    };

    private static readonly Dictionary<int, Action<Pen>> LineJoinModifications = new()
    {
        { 2, pen => pen.LineJoin = PenLineJoin.Miter },
        { 3, pen => pen.LineJoin = PenLineJoin.Round },
        { 4, pen => pen.LineJoin = PenLineJoin.Bevel },
    };

    public virtual IPen? GetPen(IColorTransform colorTransform)
    {
        var pen = new Pen(new SolidColorBrush(colorTransform.Transform(Color)), Width);

        if (DashStyleModifications.TryGetValue(Type, out var dashStyleMod))
            dashStyleMod(pen);
        if (LineCapModifications.TryGetValue(LineCap, out var lineCapMod))
            lineCapMod(pen);
        if (DashCapModifications.TryGetValue(DashCap, out var dashCapMod))
            dashCapMod(pen);
        if (LineJoinModifications.TryGetValue(LineJoin, out var lineJoinMod))
            lineJoinMod(pen);
        pen.MiterLimit = MiterLimit;

        return pen;
    }
}
