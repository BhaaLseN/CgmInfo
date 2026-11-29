using Avalonia;
using Avalonia.Media;

namespace CgmInfoGui.Visuals;

public class LineVisual : VisualBase
{
    public LineVisual(Point[] points, LineAttributeBundle lineAttributes)
    {
        Points = points;
        LineAttributes = lineAttributes;
    }
    public Point[] Points { get; }
    public LineAttributeBundle LineAttributes { get; }

    protected internal override void DrawTo(DrawingContext drawingContext, VisualContext visualContext)
    {
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            var points = Points;
            ctx.BeginFigure(points[0], isFilled: false);
            ctx.PolyLineTo(points[1..], isStroked: true);
        }
        drawingContext.DrawGeometry(null, LineAttributes.GetPen(), geo);
    }
}
