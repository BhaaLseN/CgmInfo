using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using CgmInfo.Commands.Enums;
using CgmInfo.Utilities;

namespace CgmInfoGui.Visuals;

public sealed record class FillAttributeBundle(
    Color FillColor,
    InteriorStyleType InteriorStyle,
    int HatchIndex,
    int PatternIndex,
    MetafilePoint PatternSizeHeight,
    MetafilePoint PatternSizeWidth
)
{
    internal FillAttributeBundle() : this(
        // METAFILE DEFAULTS [ISO/IEC 8632-1 8]
        InteriorStyle: InteriorStyleType.Hollow,
        HatchIndex: 1,
        PatternIndex: 1,
        PatternSizeHeight: new(0.0, 1.0),
        PatternSizeWidth: new(1.0, 0.0),
        // "device-dependant foreground color"
        FillColor: VisualBase.GetForegroundColor()
    )
    {
        PatternTable = PatternTable.SetItem(1, new[,] { { VisualBase.GetForegroundColor() } });
    }

    public ImmutableDictionary<int, Color[,]> PatternTable { get; init; } = [];
    public Matrix CoordinateTransform { get; init; }
    public double PatternSize { get; } = 10.0d;

    private static Dictionary<int, Func<Color, double, IBrush>> HatchStyles { get; } = new()
    {
        // hatch indices originally part of ISO/IEC 8632:1999
        { 1, HorizontalParallel },
        { 2, VerticalParallel },
        { 3, PositiveSlopeParallel },
        { 4, NegativeSlopeParallel },
        { 5, HorizontalVerticalCrosshatch },
        { 6, PositiveNegativeSlopeCrosshatch },
        // hatch indices later registered with the ISO/IEC 9973 Items Register
        { 7, Iron },
        { 8, Steel },
        { 9, BronzeBrassCopperCompositions },
        { 10, WhiteMetalZincLeadBabbitAlloys },
        { 11, MagnesiumAluminumAlloys },
        { 12, RubberPlasticElectricalInsulation },
        { 13, CorkFeltFabricLeatherFibre },
        { 14, ThermalInsulation },
        { 15, TitaniumRefractoryMaterial },
        { 16, MarbleSlatePorcelainGlass },
        { 17, Earth },
        { 18, Sand },
        { 19, RepeatingDot },
    };

    public IBrush? GetBrush(IColorTransform colorTransform)
    {
        switch (InteriorStyle)
        {
            case InteriorStyleType.Empty:
                return null;

            // FIXME: "hollow" means only the outline is drawn; which isn't the same as the edge.
            case InteriorStyleType.Hollow:
                return null;

            case InteriorStyleType.Solid:
                return new SolidColorBrush(colorTransform.Transform(FillColor));

            case InteriorStyleType.Pattern:
                if (PatternTable.TryGetValue(PatternIndex, out var colors))
                {
                    var origin = new Point(0, 0);
                    var width = PatternSizeWidth.ToVector();
                    var height = PatternSizeHeight.ToVector();
                    return new DrawingBrush
                    {
                        Drawing = CreatePatternDrawing(colors),
                        TileMode = TileMode.Tile,
                        Stretch = Stretch.None,
                        SourceRect = new(0, 0, 1, 1, RelativeUnit.Relative),
                        DestinationRect = new(0, 0, 1, 1, RelativeUnit.Absolute),
                        Transform = new MatrixTransform(CoordinateTransform * new Matrix(
                            width.X, width.Y,
                            height.X, height.Y,
                            origin.X, origin.Y)),
                    };
                }
                break;

            case InteriorStyleType.Hatch:
                if (HatchStyles.TryGetValue(HatchIndex, out var brushFunc))
                    return brushFunc(colorTransform.Transform(FillColor), PatternSize);

                return Hatch(colorTransform.Transform(FillColor), PatternSize, new EllipseGeometry(new(PatternSize / 2, PatternSize / 2, PatternSize / 4, PatternSize / 4)));

            // TODO: no test files for these in the WebCGM suite
            case InteriorStyleType.GeometricPattern:
                break;
            case InteriorStyleType.Interpolated:
                break;
        }

        // fallback in case we don't support the interior style, just make it solid
        var brush = new SolidColorBrush(colorTransform.Transform(FillColor));
        return brush;
    }

    #region Hatches
    private static DrawingBrush Hatch(Color color, double patternSize, params IEnumerable<Geometry> geometries)
        => Hatch(color, patternSize, transform: null, geometries);
    private static DrawingBrush Hatch(Color color, double patternSize, Transform? transform = null, params IEnumerable<Geometry> geometries)
    {
        var drawingGroup = new DrawingGroup();
        var pen = new Pen(new SolidColorBrush(color), thickness: LineWidth);
        drawingGroup.Children.AddRange(geometries.Select(geometry => new GeometryDrawing
        {
            Pen = pen,
            Geometry = geometry,
        }));
        return new DrawingBrush
        {
            Drawing = drawingGroup,
            TileMode = TileMode.Tile,
            Stretch = Stretch.None,
            DestinationRect = new(0, 0, patternSize, patternSize, RelativeUnit.Absolute),
            Transform = transform,
        };
    }
    private const double LineWidth = 1.0d;

    private static IBrush HorizontalParallel(Color color, double patternSize)
        => Hatch(color, patternSize, new LineGeometry(new(0, patternSize / 2), new(patternSize, patternSize / 2)));
    private static IBrush VerticalParallel(Color color, double patternSize)
        => Hatch(color, patternSize, new LineGeometry(new(patternSize / 2, 0), new(patternSize / 2, patternSize)));
    private static IBrush PositiveSlopeParallel(Color color, double patternSize)
        => Hatch(color, patternSize, new RotateTransform(-45), new LineGeometry(new(patternSize / 2, 0), new(patternSize / 2, patternSize * Math.Sqrt(2))));
    private static IBrush NegativeSlopeParallel(Color color, double patternSize)
        => Hatch(color, patternSize, new RotateTransform(-135), new LineGeometry(new(patternSize / 2, 0), new(patternSize / 2, patternSize * Math.Sqrt(2))));
    private static IBrush HorizontalVerticalCrosshatch(Color color, double patternSize)
        => Hatch(color, patternSize,
            new LineGeometry(new(0, patternSize / 2), new(patternSize, patternSize / 2)),
            new LineGeometry(new(patternSize / 2, 0), new(patternSize / 2, patternSize)));
    private static IBrush PositiveNegativeSlopeCrosshatch(Color color, double patternSize)
        => Hatch(color, patternSize, new RotateTransform(45),
            new LineGeometry(new(patternSize / 2, 0), new(patternSize / 2, patternSize * Math.Sqrt(2))),
            new LineGeometry(new(0, patternSize / 2), new(patternSize * Math.Sqrt(2), patternSize / 2)));

    // Iron is defined as a strictly 45 degree positive slope...which is exactly what we already do.
    // Positive Slope merely defines ascending, not necessarily 45 degrees though.
    private static IBrush Iron(Color color, double patternSize) => PositiveSlopeParallel(color, patternSize);
    private static IBrush Steel(Color color, double patternSize)
        => Hatch(color, patternSize, new RotateTransform(-45),
            new LineGeometry(new(2 * patternSize / 5, 0), new(2 * patternSize / 5, patternSize * Math.Sqrt(2))),
            new LineGeometry(new(3 * patternSize / 5, 0), new(3 * patternSize / 5, patternSize * Math.Sqrt(2))));
    private static IBrush BronzeBrassCopperCompositions(Color color, double patternSize)
        => Hatch(color, patternSize, new RotateTransform(-45),
            new LineGeometry(new(1 * patternSize / 4, 0), new(1 * patternSize / 4, patternSize * Math.Sqrt(2))),
            new LineGeometry(new(3 * patternSize / 4, 1 * patternSize / 7), new(3 * patternSize / 4, 6 * patternSize / 7)));
    // White Metal, Zinc, Lead, Babbit and Alloys are defined as a strictly 45 degree positive slope/135 degree negative slope cross-hatch...which is exactly what we already do.
    // Positive/Negative Slope merely defines ascending/descending, not necessarily 45/135 degrees though.
    private static IBrush WhiteMetalZincLeadBabbitAlloys(Color color, double patternSize) => PositiveNegativeSlopeCrosshatch(color, patternSize);
    private static IBrush MagnesiumAluminumAlloys(Color color, double patternSize)
    {
        double halfWidth = patternSize * Math.Sqrt(2);
        double fullWidth = halfWidth * 2;
        return Hatch(color, patternSize * 2, new RotateTransform(-45),
            new LineGeometry(new(1 * fullWidth / 3, 0), new(1 * fullWidth / 3, fullWidth)),
            new LineGeometry(new(0, 1 * fullWidth / 3), new(halfWidth, 1 * fullWidth / 3)),
            new LineGeometry(new(2 * fullWidth / 3, 0), new(2 * fullWidth / 3, fullWidth)),
            new LineGeometry(new(halfWidth, 2 * fullWidth / 3), new(2 * halfWidth, 2 * fullWidth / 3)));
    }
    private static IBrush RubberPlasticElectricalInsulation(Color color, double patternSize)
    {
        double doubleWidth = patternSize * 2;
        double diagonal = patternSize * Math.Sqrt(2);
        return Hatch(color, doubleWidth, new RotateTransform(-45),
            new LineGeometry(new(1 * doubleWidth / 7, 0), new(1 * doubleWidth / 7, 2 * diagonal)),
            new LineGeometry(new(2 * doubleWidth / 7, 0), new(2 * doubleWidth / 7, 2 * diagonal)),
            new LineGeometry(new(3 * doubleWidth / 7, 0), new(3 * doubleWidth / 7, 2 * diagonal)),
            new LineGeometry(new(4 * doubleWidth / 7, 0), new(4 * doubleWidth / 7, 2 * diagonal)));
    }
    private static IBrush CorkFeltFabricLeatherFibre(Color color, double patternSize)
    {
        double inset = LineWidth / 2;
        double endSize = patternSize / 8;
        double y = patternSize / 2;
        return Hatch(color, patternSize * 2,
            new PolylineGeometry([
                new(inset, y - endSize),
                new(endSize, y),
                new(patternSize - endSize, y),
                new(patternSize - inset, y + endSize)
            ], isFilled: false),
            new PolylineGeometry([
                new(patternSize + inset, patternSize + y - endSize),
                new(patternSize + endSize, patternSize + y),
                new(2 * patternSize - endSize, patternSize + y),
                new(2 * patternSize - inset, patternSize + y + endSize)
            ], isFilled: false));
    }
    private static IBrush ThermalInsulation(Color color, double patternSize)
    {
        double outset = LineWidth / 2;
        double diagonalOutset = LineWidth / Math.Sqrt(2);
        double diagonal = patternSize * Math.Sqrt(2);
        // NOTE: these slightly extend beyond where they should be; otherwise they clip and don't make a continuous pattern.
        //       the stairs are drawn along a diagonal and rotated back to upright, so we need to adjust for the diagonal as well.
        //       the continuous line however is drawn straight (with regular outset), then flipped up.
        return Hatch(color, diagonal, new RotateTransform(-45),
            new PolylineGeometry([
                new(diagonal / 2 - diagonalOutset, -diagonalOutset),
                new(3 * diagonal / 4, 1 * diagonal / 4),
                new(1 * diagonal / 4, 3 * diagonal / 4),
                new(diagonal / 2 + diagonalOutset, diagonal + diagonalOutset)
            ], isFilled: false),
            new LineGeometry(new(diagonal / 2, -outset), new(diagonal / 2, diagonal + outset)));
    }
    private static IBrush TitaniumRefractoryMaterial(Color color, double patternSize)
        => Hatch(color, patternSize, new RotateTransform(-45),
            new LineGeometry(new(1 * patternSize / 8, 0), new(1 * patternSize / 8, patternSize * Math.Sqrt(2))),
            new LineGeometry(new(3 * patternSize / 8, 1 * patternSize / 7), new(3 * patternSize / 8, 6 * patternSize / 7)),
            new LineGeometry(new(5 * patternSize / 8, 0), new(5 * patternSize / 8, patternSize * Math.Sqrt(2))));
    private static IBrush MarbleSlatePorcelainGlass(Color color, double patternSize)
    {
        double diagonal = patternSize * Math.Sqrt(2);
        return Hatch(color, patternSize, new RotateTransform(-45),
            new LineGeometry(new(1 * patternSize / 4, 0), new(1 * patternSize / 4, diagonal / 2)),
            new LineGeometry(new(3 * patternSize / 4, diagonal / 2), new(3 * patternSize / 4, diagonal)));
    }
    private static IBrush Earth(Color color, double patternSize)
    {
        double inset = LineWidth;
        double lineLength = patternSize - 2 * inset;
        return Hatch(color, patternSize * 2,
            new LineGeometry(new(0 * patternSize + inset + 0 * lineLength / 2, 0 * patternSize + inset + 0 * lineLength / 2), new(0 * patternSize + inset + 0 * lineLength / 2, 0 * patternSize + inset + 0 * lineLength / 2 + lineLength)),
            new LineGeometry(new(0 * patternSize + inset + 1 * lineLength / 2, 0 * patternSize + inset + 0 * lineLength / 2), new(0 * patternSize + inset + 1 * lineLength / 2, 0 * patternSize + inset + 0 * lineLength / 2 + lineLength)),
            new LineGeometry(new(0 * patternSize + inset + 2 * lineLength / 2, 0 * patternSize + inset + 0 * lineLength / 2), new(0 * patternSize + inset + 2 * lineLength / 2, 0 * patternSize + inset + 0 * lineLength / 2 + lineLength)),

            new LineGeometry(new(1 * patternSize + inset + 0 * lineLength / 2, 0 * patternSize + inset + 0 * lineLength / 2), new(1 * patternSize + inset + 0 * lineLength / 2 + lineLength, 0 * patternSize + inset + 0 * lineLength / 2)),
            new LineGeometry(new(1 * patternSize + inset + 0 * lineLength / 2, 0 * patternSize + inset + 1 * lineLength / 2), new(1 * patternSize + inset + 0 * lineLength / 2 + lineLength, 0 * patternSize + inset + 1 * lineLength / 2)),
            new LineGeometry(new(1 * patternSize + inset + 0 * lineLength / 2, 0 * patternSize + inset + 2 * lineLength / 2), new(1 * patternSize + inset + 0 * lineLength / 2 + lineLength, 0 * patternSize + inset + 2 * lineLength / 2)),

            new LineGeometry(new(1 * patternSize + inset + 0 * lineLength / 2, 1 * patternSize + inset + 0 * lineLength / 2), new(1 * patternSize + inset + 0 * lineLength / 2, 1 * patternSize + inset + 0 * lineLength / 2 + lineLength)),
            new LineGeometry(new(1 * patternSize + inset + 1 * lineLength / 2, 1 * patternSize + inset + 0 * lineLength / 2), new(1 * patternSize + inset + 1 * lineLength / 2, 1 * patternSize + inset + 0 * lineLength / 2 + lineLength)),
            new LineGeometry(new(1 * patternSize + inset + 2 * lineLength / 2, 1 * patternSize + inset + 0 * lineLength / 2), new(1 * patternSize + inset + 2 * lineLength / 2, 1 * patternSize + inset + 0 * lineLength / 2 + lineLength)),

            new LineGeometry(new(0 * patternSize + inset + 0 * lineLength / 2, 1 * patternSize + inset + 0 * lineLength / 2), new(0 * patternSize + inset + 0 * lineLength / 2 + lineLength, 1 * patternSize + inset + 0 * lineLength / 2)),
            new LineGeometry(new(0 * patternSize + inset + 0 * lineLength / 2, 1 * patternSize + inset + 1 * lineLength / 2), new(0 * patternSize + inset + 0 * lineLength / 2 + lineLength, 1 * patternSize + inset + 1 * lineLength / 2)),
            new LineGeometry(new(0 * patternSize + inset + 0 * lineLength / 2, 1 * patternSize + inset + 2 * lineLength / 2), new(0 * patternSize + inset + 0 * lineLength / 2 + lineLength, 1 * patternSize + inset + 2 * lineLength / 2)));
    }
    private static IBrush Sand(Color color, double patternSize)
        => Hatch(color, patternSize, CreateSandPattern(patternSize));
    private static List<Geometry> CreateSandPattern(double patternSize)
    {
        // random-ish points on a 10 by 10 grid
        Point[] points =
        [
            new(0.9, 1.0),
            new(2.4, 0.7),
            new(4.7, 1.4),
            new(7.9, 0.9),
            new(9.0, 2.3),
            new(1.6, 3.1),
            new(3.8, 2.8),
            new(6.1, 3.7),
            new(8.2, 4.1),
            new(0.7, 5.8),
            new(2.9, 5.3),
            new(5.1, 5.9),
            new(7.4, 6.2),
            new(9.0, 7.1),
            new(1.4, 8.3),
            new(3.9, 9.0),
            new(6.2, 8.4),
            new(8.1, 9.0),
        ];

        double scale = patternSize / 10.0;
        double radius = 0.12 * scale;

        return points
            .Select(p => new EllipseGeometry(new(
                new Point(p.X * scale, p.Y * scale),
                new Size(radius, radius))))
            .Cast<Geometry>()
            .ToList();
    }
    private static IBrush RepeatingDot(Color color, double patternSize)
    {
        const double radius = 0.12;
        return Hatch(color, patternSize,
            new EllipseGeometry(new(new Point(0 * patternSize / 4, 0 * patternSize / 4), new Size(radius, radius))),
            new EllipseGeometry(new(new Point(0 * patternSize / 4, 2 * patternSize / 4), new Size(radius, radius))),
            new EllipseGeometry(new(new Point(2 * patternSize / 4, 0 * patternSize / 4), new Size(radius, radius))),
            new EllipseGeometry(new(new Point(1 * patternSize / 4, 1 * patternSize / 4), new Size(radius, radius))),
            new EllipseGeometry(new(new Point(1 * patternSize / 4, 3 * patternSize / 4), new Size(radius, radius))),
            new EllipseGeometry(new(new Point(2 * patternSize / 4, 2 * patternSize / 4), new Size(radius, radius))),
            new EllipseGeometry(new(new Point(3 * patternSize / 4, 1 * patternSize / 4), new Size(radius, radius))),
            new EllipseGeometry(new(new Point(3 * patternSize / 4, 3 * patternSize / 4), new Size(radius, radius))));
    }
    #endregion

    public static DrawingGroup CreatePatternDrawing(Color[,] colors)
    {
        int columns = colors.GetLength(0);
        int rows = colors.GetLength(1);

        var group = new DrawingGroup();

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                var geometry = new RectangleGeometry(new((double)x / columns, (double)y / rows, 1.0, 1.0));
                var brush = new SolidColorBrush(colors[x, y]);
                group.Children.Add(new GeometryDrawing
                {
                    Geometry = geometry,
                    Brush = brush,
                    // TODO: this is a weak attempt of fixing aliasing issues, since we're technically drawing a lot of background rectangles that don't fully overlap.
                    Pen = new Pen(brush, thickness: 0.001),
                });
            }
        }

        return group;
    }
}
