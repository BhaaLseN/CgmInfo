using Avalonia;
using Avalonia.Media;

namespace CgmInfoGui.Visuals;

public class LineVisual : VisualBase
{
    public LineVisual(Point[] points, LineAttributeBundle lineAttributes, bool isClosed = false)
    {
        Points = points;
        LineAttributes = lineAttributes;
        IsClosed = isClosed;
    }
    public Point[] Points { get; }
    public LineAttributeBundle LineAttributes { get; }
    public bool IsClosed { get; }

    protected internal override void DrawTo(DrawingContext drawingContext, VisualContext visualContext)
    {
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            var points = Points;
            if (IsClosed)
                points = [.. points, points[0]];
            ctx.BeginFigure(points[0], isFilled: false);
            ctx.PolyLineTo(points[1..], isStroked: true);
        }
        drawingContext.DrawGeometry(null, LineAttributes.GetPen(GetColorTransform()), geo);
    }
}
