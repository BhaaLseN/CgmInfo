using System;
using Avalonia;
using Avalonia.Media;

namespace CgmInfoGui.Visuals;

public class ArcVisual : VisualBase
{
    private ArcVisual(Point center, Point start, Point end, ArcCloseType closeType, EdgeAttributeBundle edgeAttributes, FillAttributeBundle fillAttributes)
    {
        Center = center;
        Start = start;
        End = end;
        CloseType = closeType;
        EdgeAttributes = edgeAttributes;
        FillAttributes = fillAttributes;
    }
    public ArcVisual(Point center, Point start, Point end, double radius, ArcCloseType closeType, EdgeAttributeBundle edgeAttributes, FillAttributeBundle fillAttributes)
        : this(center, start, end, closeType, edgeAttributes, fillAttributes)
    {
        RadiusY = RadiusX = radius;
    }

    public ArcVisual(Point center, Point firstConjugateDiameter, Point secondConjugateDiameter, Point start, Point end, ArcCloseType closeType, EdgeAttributeBundle edgeAttributes, FillAttributeBundle fillAttributes)
        : this(center, start, end, closeType, edgeAttributes, fillAttributes)
    {
        // figure out the actual ellipse vectors from the center
        double ux = firstConjugateDiameter.X - center.X;
        double uy = firstConjugateDiameter.Y - center.Y;
        double vx = secondConjugateDiameter.X - center.X;
        double vy = secondConjugateDiameter.Y - center.Y;

        double determinant = (ux * vy) - (uy * vx);
        Sweep = determinant < 0 ? SweepDirection.CounterClockwise : SweepDirection.Clockwise;

        // Calculate the ellipse's squared spread along and across the coordinate axes.
        double xSpread = (ux * ux) + (vx * vx);
        double xySpread = (ux * uy) + (vx * vy);
        double ySpread = (uy * uy) + (vy * vy);

        double discriminant = Math.Sqrt(((xSpread - ySpread) * (xSpread - ySpread)) + (4 * xySpread * xySpread));
        RadiusX = Math.Sqrt((xSpread + ySpread + discriminant) / 2);
        RadiusY = Math.Sqrt((xSpread + ySpread - discriminant) / 2);

        Rotation = 0.5 * Math.Atan2(2 * xySpread, xSpread - ySpread);
    }

    public Point Center { get; }
    public Point Start { get; }
    public Point End { get; }
    public double RadiusX { get; }
    public double RadiusY { get; }
    public double Rotation { get; }
    public ArcCloseType CloseType { get; }
    public SweepDirection Sweep { get; }
    public EdgeAttributeBundle EdgeAttributes { get; }
    public FillAttributeBundle FillAttributes { get; }

    private Point GetEllipseIntersection(Vector direction)
    {
        double cos = Math.Cos(Rotation);
        double sin = Math.Sin(Rotation);

        // Transform direction into ellipse-local coordinates.
        double dx = (direction.X * cos) + (direction.Y * sin);
        double dy = (-direction.X * sin) + (direction.Y * cos);

        double factor = 1.0 / Math.Sqrt((dx * dx / (RadiusX * RadiusX)) + (dy * dy / (RadiusY * RadiusY)));

        // Transform intersection back into world coordinates.
        return Center + new Vector(((dx * cos) - (dy * sin)) * factor, ((dx * sin) + (dy * cos)) * factor);
    }
    private double GetLocalAngle(Point point)
    {
        double dx = point.X - Center.X;
        double dy = point.Y - Center.Y;

        double cos = Math.Cos(Rotation);
        double sin = Math.Sin(Rotation);

        double x = (dx * cos) + (dy * sin);
        double y = (-dx * sin) + (dy * cos);

        return Math.Atan2(y / RadiusY, x / RadiusX);
    }
    protected internal override void DrawTo(DrawingContext drawingContext, VisualContext visualContext)
    {
        var startPoint = GetEllipseIntersection(Start);
        var endPoint = GetEllipseIntersection(End);
        double startAngle = GetLocalAngle(startPoint);
        double endAngle = GetLocalAngle(endPoint);

        double sweepAngle;

        if (Sweep == SweepDirection.Clockwise)
            sweepAngle = endAngle - startAngle;
        else
            sweepAngle = startAngle - endAngle;

        if (sweepAngle < 0)
            sweepAngle += 2 * Math.PI;

        if (sweepAngle == 0)
        {
            drawingContext.DrawEllipse(FillAttributes.GetBrush(GetColorTransform()), EdgeAttributes.GetPen(GetColorTransform()), Center, RadiusX, RadiusY);
        }
        else
        {
            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                ctx.BeginFigure(startPoint, isFilled: CloseType != ArcCloseType.None);

                ctx.ArcTo(
                    endPoint,
                    new Size(RadiusX, RadiusY),
                    RadiansToDegrees(Rotation),
                    isLargeArc: sweepAngle > Math.PI,
                    Sweep,
                    isStroked: true);

                if (CloseType == ArcCloseType.Pie)
                    ctx.LineTo(Center, isStroked: true);

                ctx.EndFigure(isClosed: CloseType != ArcCloseType.None);
            }
            drawingContext.DrawGeometry(FillAttributes.GetBrush(GetColorTransform()), EdgeAttributes.GetPen(GetColorTransform()), geo);
        }
    }
}
public enum ArcCloseType
{
    None,
    Chord,
    Pie,
}
