using Avalonia;
using Avalonia.Media;

namespace CgmInfoGui.Visuals;

public class RectangleVisual : VisualBase
{
    public RectangleVisual(Point firstCorner, Point secondCorner, EdgeAttributeBundle edgeAttributes)
    {
        FirstCorner = firstCorner;
        SecondCorner = secondCorner;
        EdgeAttributes = edgeAttributes;
    }

    public Point FirstCorner { get; }
    public Point SecondCorner { get; }
    public EdgeAttributeBundle EdgeAttributes { get; }

    protected internal override void DrawTo(DrawingContext drawingContext, VisualContext visualContext)
    {
        // FIXME: use INTERIOR* here.
        drawingContext.DrawRectangle(null, EdgeAttributes.GetPen(GetColorTransform()), new Rect(FirstCorner, SecondCorner));
    }
}
