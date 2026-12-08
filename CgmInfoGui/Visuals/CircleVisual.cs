using Avalonia;
using Avalonia.Media;

namespace CgmInfoGui.Visuals;

public class CircleVisual : VisualBase
{
    public CircleVisual(Point center, double radius, EdgeAttributeBundle edgeAttributes, FillAttributeBundle fillAttributes)
    {
        Center = center;
        Radius = radius;
        EdgeAttributes = edgeAttributes;
        FillAttributes = fillAttributes;
    }
    public Point Center { get; }
    public double Radius { get; }
    public EdgeAttributeBundle EdgeAttributes { get; }
    public FillAttributeBundle FillAttributes { get; }

    protected internal override void DrawTo(DrawingContext drawingContext, VisualContext visualContext)
    {
        drawingContext.DrawEllipse(FillAttributes.GetBrush(GetColorTransform()), EdgeAttributes.GetPen(GetColorTransform()), Center, Radius, Radius);
    }
}
