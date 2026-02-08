using System;
using Avalonia;

namespace CgmInfoGui.Visuals;

public class VisualContext
{
    public VisualContext(Rect geometryExtent, double directionX, double directionY)
    {
        GeometryExtent = geometryExtent;
        DirectionX = directionX;
        DirectionY = directionY;
    }
    public Rect GeometryExtent { get; }
    public double DirectionX { get; }
    public double DirectionY { get; }

    /// <summary>
    /// Returns the calculated angle from <paramref name="x"/> and <paramref name="y"/>,
    /// corrected for the coordinate system orientation.
    /// </summary>
    /// <param name="y"></param>
    /// <param name="x"></param>
    /// <returns>Math.Atan2(<paramref name="y"/>, <paramref name="x"/>)</returns>
    public double Angle(double y, double x)
    {
        if (DirectionX == -1.0)
            x *= -1.0;
        if (DirectionY == 1.0)
            y *= -1.0;

        return Math.Atan2(y, x);
    }
}
