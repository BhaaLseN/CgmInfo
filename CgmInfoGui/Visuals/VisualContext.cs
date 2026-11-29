using System;
using Avalonia;

namespace CgmInfoGui.Visuals;

public class VisualContext
{
    public VisualContext(Rect vdcExtent)
    {
        VdcExtent = vdcExtent;
    }

    public Rect VdcExtent { get; }

    /// <summary>
    /// Returns the calculated angle from <paramref name="x"/> and <paramref name="y"/>,
    /// corrected for the coordinate system orientation.
    /// </summary>
    /// <param name="y"></param>
    /// <param name="x"></param>
    /// <returns>Math.Atan2(<paramref name="y"/>, <paramref name="x"/>)</returns>
    public double Angle(double y, double x)
    {
        return Math.Atan2(y, x);
    }
}
