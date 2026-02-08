using System;
using System.Globalization;
using Avalonia;
using Avalonia.Media;
using CgmInfo.Utilities;
using CgmInfoGui.Traversal;

namespace CgmInfoGui.Visuals;

public class TextVisual : VisualBase
{
    public TextVisual(string text, Point location, FontFamily fontFamily, double fontSize, Color fontColor, MetafileMatrix orientation)
    {
        Text = text;
        Location = location;
        Font = fontFamily;
        FontSize = fontSize;
        FontColor = fontColor;
        Orientation = orientation;
    }

    public string Text { get; set; }
    public Point Location { get; internal set; }
    public double FontSize { get; }
    public Color FontColor { get; }
    public FontFamily Font { get; }
    public MetafileMatrix Orientation { get; }

    protected internal override void DrawTo(DrawingContext drawingContext, VisualContext visualContext)
    {
        var formattedText = CreateFormattedText(new SolidColorBrush(FontColor));
        using (drawingContext.PushTransform(Transform))
        using (drawingContext.PushTransform(new Matrix(Orientation.A11, Orientation.A12, Orientation.A21, Orientation.A22, Location.X, Location.Y)))
        {
            // TODO: because we flip coordinate systems a bunch, we don't quite hit the correct text location.
            //       this is only an approximation, but it's good enough for now.
            double caplineOffset = formattedText.Baseline - (Math.Min(FontSize, MaxFontEmSize) * (1.0 - GraphicalElementContext.TextAttributeValues.CharacterHeightToFontSize));
            drawingContext.DrawText(formattedText, new Point(0, -caplineOffset));
        }
    }

    // from Avalonia.Media.FormattedText, otherwise it may throw.
    // some metafile generators seem to do wonky things with integer VDCs and may exceed this value.
    private const double MaxFontEmSize = 35791.394066666668;

    internal FormattedText CreateFormattedText(IBrush? textColor)
    {
        double preferredEmSize = Math.Min(FontSize, MaxFontEmSize);
        return new FormattedText(Text, CultureInfo.GetCultureInfo("en"), FlowDirection.LeftToRight, new Typeface(Font, FontStyle.Normal, FontWeight.Normal, FontStretch.Normal), preferredEmSize, textColor);
    }
}
