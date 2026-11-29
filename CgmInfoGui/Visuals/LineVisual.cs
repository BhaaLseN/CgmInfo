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

    protected internal override void DrawTo(DrawingContext drawingContext)
    {
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(Points[0], isFilled: false);
            ctx.PolyLineTo(Points[1..], isStroked: true);
        }
        drawingContext.DrawGeometry(null, LineAttributes.GetPen(), geo);
    }
}
