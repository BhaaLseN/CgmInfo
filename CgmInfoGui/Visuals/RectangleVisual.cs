using Avalonia;
using Avalonia.Media;

namespace CgmInfoGui.Visuals;

public class RectangleVisual : VisualBase
{
    public RectangleVisual(Point firstCorner, Point secondCorner, EdgeAttributeBundle edgeAttributes, FillAttributeBundle fillAttributes)
    {
        FirstCorner = firstCorner;
        SecondCorner = secondCorner;
        EdgeAttributes = edgeAttributes;
        FillAttributes = fillAttributes;
    }

    public Point FirstCorner { get; }
    public Point SecondCorner { get; }
    public EdgeAttributeBundle EdgeAttributes { get; }
    public FillAttributeBundle FillAttributes { get; }

    protected internal override void DrawTo(DrawingContext drawingContext, VisualContext visualContext)
    {
        drawingContext.DrawRectangle(FillAttributes.GetBrush(GetColorTransform()), EdgeAttributes.GetPen(GetColorTransform()), new Rect(FirstCorner, SecondCorner));
    }
}
