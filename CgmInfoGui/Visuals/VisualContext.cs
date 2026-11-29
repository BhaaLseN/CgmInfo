using Avalonia;

namespace CgmInfoGui.Visuals;

public class VisualContext
{
    public VisualContext(Rect vdcExtent)
    {
        VdcExtent = vdcExtent;
    }

    public Rect VdcExtent { get; }
}
