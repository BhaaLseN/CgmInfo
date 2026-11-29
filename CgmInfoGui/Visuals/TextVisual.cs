using System;
using System.Globalization;
using Avalonia;
using Avalonia.Media;

namespace CgmInfoGui.Visuals;

public class TextVisual : VisualBase
{
    public TextVisual(string text, Point location, TextAttributeBundle textAttributes)
    {
        Text = text;
        Location = location;
        TextAttributes = textAttributes;
        RenderFontSize = Math.Min(textAttributes.GetFontSize(), MaxFontEmSize);
    }

    public string Text { get; set; }
    public Point Location { get; internal set; }
    public TextAttributeBundle TextAttributes { get; }
    public double RenderFontSize { get; }

    protected internal override void DrawTo(DrawingContext drawingContext, VisualContext visualContext)
    {
        var formattedText = CreateFormattedText(new SolidColorBrush(TextAttributes.TextColor));
        // VdcExtent.Height represents the Y-diration.
        // offset by character height if negative, since FormattedText has top/left origin while the metafile text has bottom/left;
        // and the global transform flips it over if we're negative.
        double baselineOffset = visualContext.VdcExtent.Height < 0 ? formattedText.Height : 0;
        var orientation = TextAttributes.CharacterOrientation;
        using (drawingContext.PushTransform(new Matrix(orientation.A11, orientation.A12, orientation.A21, orientation.A22, Location.X, Location.Y - baselineOffset)))
        {
            // because we flip coordinate systems a bunch, we don't quite hit the correct text location.
            // this is pretty close, but it's good enough for now.
            // TODO: figure out if this is actually "correct" correct, or whether it just looks correct by chance.
            double caplineOffset = (formattedText.Baseline - (RenderFontSize * (1.0 - TextAttributeBundle.CharacterHeightToFontSize))) / 2;
            drawingContext.DrawText(formattedText, new Point(0, -caplineOffset));
        }
    }

    // from Avalonia.Media.FormattedText, otherwise it may throw.
    // some metafile generators seem to do wonky things with integer VDCs and may exceed this value.
    private const double MaxFontEmSize = 35791.394066666668;

    internal FormattedText CreateFormattedText(IBrush? textColor)
    {
        return new FormattedText(Text, CultureInfo.GetCultureInfo("en"), FlowDirection.LeftToRight, new Typeface(TextAttributes.GetFontFamily(), FontStyle.Normal, FontWeight.Normal, FontStretch.Normal), RenderFontSize, textColor);
    }
}
