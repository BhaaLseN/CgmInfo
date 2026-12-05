using Avalonia;
using Avalonia.Media;

namespace CgmInfoGui.Visuals;

public class CircleVisual : VisualBase
{
    public CircleVisual(Point center, double radius, EdgeAttributeBundle edgeAttributes)
    {
        Center = center;
        Radius = radius;
        EdgeAttributes = edgeAttributes;
    }
    public Point Center { get; }
    public double Radius { get; }
    public EdgeAttributeBundle EdgeAttributes { get; }

    protected internal override void DrawTo(DrawingContext drawingContext, VisualContext visualContext)
    {
        // FIXME: use INTERIOR* here.
        drawingContext.DrawEllipse(null, EdgeAttributes.GetPen(GetColorTransform()), Center, Radius, Radius);
    }
}
