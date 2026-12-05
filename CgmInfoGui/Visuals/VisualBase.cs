using System;
using Avalonia;
using Avalonia.Media;

namespace CgmInfoGui.Visuals;

public abstract class VisualBase
{
    public VisualContainer? ParentContainer { get; internal set; }

    protected internal abstract void DrawTo(DrawingContext drawingContext, VisualContext visualContext);

    private static readonly Lazy<Pen> Black = new(() =>
    {
        var black = new Pen(Brushes.Black, 1);
        return black;
    });
    protected static Pen GetBlack() => Black.Value;

    // TODO: this might not work with dynamic theme changes.
    private static readonly Lazy<Color> ForegroundColor = new(() => Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark ? Colors.LightGray : Colors.DarkGray);
    protected internal static Color GetForegroundColor() => ForegroundColor.Value;

    private static readonly Lazy<Color> BackgroundColor = new(() => Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark ? Colors.DarkGray : Colors.LightGray);
    protected internal static Color GetBackgroundColor() => BackgroundColor.Value;

    private static readonly Lazy<IColorTransform> ColorTransform = new(() => Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark ? IColorTransform.Dark : IColorTransform.Light);
    protected internal static IColorTransform GetColorTransform() => ColorTransform.Value;

    protected static IBrush GetSolidBrush(Color color)
    {
        var brushColor = GetColorTransform().Transform(color);
        return new SolidColorBrush(brushColor);
    }

    public static double RadiansToDegrees(double rad)
    {
        return 180 / Math.PI * rad;
    }
    public static double Distance(Point p1, Point p2)
    {
        return Math.Sqrt(Math.Pow(p2.X - p1.X, 2.0) + Math.Pow(p2.Y - p1.Y, 2.0));
    }
}
