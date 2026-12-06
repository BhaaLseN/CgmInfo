using System;
using Avalonia;
using Avalonia.Media;

namespace CgmInfoGui.Visuals;

public class EllipseVisual : VisualBase
{
    public EllipseVisual(Point center, Point firstConjugateDiameter, Point secondConjugateDiameter, EdgeAttributeBundle edgeAttributes, FillAttributeBundle fillAttributes)
    {
        Center = center;
        FirstConjugateDiameter = firstConjugateDiameter;
        SecondConjugateDiameter = secondConjugateDiameter;

        // figure out the actual ellipse vectors from the center
        double ux = firstConjugateDiameter.X - center.X;
        double uy = firstConjugateDiameter.Y - center.Y;
        double vx = secondConjugateDiameter.X - center.X;
        double vy = secondConjugateDiameter.Y - center.Y;

        // calculate the ellipse's squared spread along and across the coordinate axes
        double xSpread = (ux * ux) + (vx * vx);
        double xyCorrelation = (ux * uy) + (vx * vy);
        double ySpread = (uy * uy) + (vy * vy);

        double discriminant = Math.Sqrt(((xSpread - ySpread) * (xSpread - ySpread)) + (4 * xyCorrelation * xyCorrelation));

        RadiusX = Math.Sqrt((xSpread + ySpread + discriminant) / 2);
        RadiusY = Math.Sqrt((xSpread + ySpread - discriminant) / 2);

        Rotation = 0.5 * Math.Atan2(2 * xyCorrelation, xSpread - ySpread);
        EdgeAttributes = edgeAttributes;
        FillAttributes = fillAttributes;
    }
    public Point Center { get; }
    public Point FirstConjugateDiameter { get; }
    public Point SecondConjugateDiameter { get; }

    public double RadiusX { get; }
    public double RadiusY { get; }
    public double Rotation { get; }

    public EdgeAttributeBundle EdgeAttributes { get; }
    public FillAttributeBundle FillAttributes { get; }

    protected internal override void DrawTo(DrawingContext drawingContext, VisualContext visualContext)
    {
        using (drawingContext.PushTransform(Matrix.CreateRotation(Rotation, Center)))
        {
            drawingContext.DrawEllipse(
                FillAttributes.GetBrush(GetColorTransform()),
                EdgeAttributes.GetPen(GetColorTransform()),
                Center,
                RadiusX,
                RadiusY);
        }
    }
}
