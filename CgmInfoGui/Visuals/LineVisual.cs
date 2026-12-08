using System;
using Avalonia;
using Avalonia.Media;

namespace CgmInfoGui.Visuals;

public class LineVisual : VisualBase
{
    public LineVisual(Point[] points, LineAttributeBundle lineAttributes, FillAttributeBundle? fillAttributes = null)
    {
        Points = points;
        LineAttributes = lineAttributes;
        IsClosed = fillAttributes != null;
        FillAttributes = fillAttributes;
    }
    public Point[] Points { get; }
    public LineAttributeBundle LineAttributes { get; }
    public FillAttributeBundle? FillAttributes { get; }
    public bool IsClosed { get; }

    private const double MarkerMultiplier = 4.0;

    protected internal override void DrawTo(DrawingContext drawingContext, VisualContext visualContext)
    {
        // handle line styles that draw fancy end caps
        // we can't fiddle that into the Pen, it needs to be geometry.
        if (!IsClosed)
        {
            if (LineAttributes.Type is 6 or 8) // arrow at the end
            {
                drawingContext.DrawGeometry(
                    LineAttributes.GetPen(GetColorTransform())?.Brush,
                    null,
                    ArrowEnd(Points[^2], Points[^1], LineAttributes.Width));
                // move the end point back to account for the arrow
                Points[^1] = MoveBack(Points[^2], Points[^1], LineAttributes.Width * MarkerMultiplier * 6.0);
            }
            if (LineAttributes.Type == 7) // dot at the end
            {
                var endPoint = Points[^1];
                double radius = MarkerMultiplier * LineAttributes.Width;

                drawingContext.DrawEllipse(
                    LineAttributes.GetPen(GetColorTransform())?.Brush,
                    null,
                    endPoint,
                    radius,
                    radius);
            }
            if (LineAttributes.Type == 8) // arrow on both ends
            {
                drawingContext.DrawGeometry(
                    LineAttributes.GetPen(GetColorTransform())?.Brush,
                    null,
                    ArrowEnd(Points[1], Points[0], LineAttributes.Width));
                // move the start point back to account for the arrow
                Points[0] = MoveBack(Points[1], Points[0], LineAttributes.Width * MarkerMultiplier * 6.0);
            }
        }

        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            var points = Points;
            if (IsClosed)
                points = [.. points, points[0]];
            ctx.BeginFigure(points[0], isFilled: FillAttributes != null);
            ctx.PolyLineTo(points[1..], isStroked: true);
        }
        drawingContext.DrawGeometry(FillAttributes?.GetBrush(GetColorTransform()), LineAttributes.GetPen(GetColorTransform()), geo);
    }
    private static StreamGeometry ArrowEnd(Point previous, Point end, double penWidth)
    {
        // Direction of the last segment
        double dx = end.X - previous.X;
        double dy = end.Y - previous.Y;
        double angle = Math.Atan2(dy, dx);

        // Arrowhead dimensions
        penWidth *= MarkerMultiplier;
        double length = penWidth * 6.0;
        double halfWidth = penWidth * 1.5;

        // Arrow tip is exactly at the polyline endpoint
        var tip = end;

        // Base is behind the endpoint
        var baseCenter = new Point(end.X - (length * Math.Cos(angle)), end.Y - (length * Math.Sin(angle)));
        var left = new Point(baseCenter.X - (halfWidth * Math.Sin(angle)), baseCenter.Y + (halfWidth * Math.Cos(angle)));
        var right = new Point(baseCenter.X + (halfWidth * Math.Sin(angle)), baseCenter.Y - (halfWidth * Math.Cos(angle)));

        var arrow = new StreamGeometry();

        using (var ctx = arrow.Open())
        {
            ctx.BeginFigure(tip, isFilled: true);
            ctx.LineTo(left);
            ctx.LineTo(right);
            ctx.EndFigure(isClosed: true);
        }

        return arrow;
    }
    private static Point MoveBack(Point previous, Point end, double delta)
    {
        double dx = end.X - previous.X;
        double dy = end.Y - previous.Y;
        double distance = Math.Sqrt((dx * dx) + (dy * dy));

        return new Point(end.X - (dx / distance * delta), end.Y - (dy / distance * delta));
    }
}
