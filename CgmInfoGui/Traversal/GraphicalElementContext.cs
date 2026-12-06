using System;
using System.Collections.Generic;
using Avalonia;
using CgmInfo.Commands.ApplicationStructureDescriptor;
using CgmInfo.Commands.Delimiter;
using CgmInfo.Commands.Enums;
using CgmInfoGui.ViewModels.Nodes;
using CgmInfoGui.Visuals;

namespace CgmInfoGui.Traversal;

public class GraphicalElementContext
{
    public GraphicalElementContext()
    {
        CurrentLevel = Visuals.NoContainer;
    }

    public TextVisual? LastText { get; set; }
    public VisualRoot Visuals { get; } = new();

    public LineAttributeBundle LineAttributes { get; internal set; } = new();
    public EdgeAttributeBundle EdgeAttributes { get; internal set; } = new();
    public FillAttributeBundle FillAttributes { get; internal set; } = new();
    public TextAttributeBundle TextAttributes { get; internal set; } = new();

    public void Add(VisualBase visual)
    {
        Visuals.Add(visual);
        visual.ParentContainer = CurrentLevel;
        CurrentLevel.VisualCount++;
    }

    public VisualContainer CurrentLevel { get; private set; }
    private readonly Stack<VisualContainer> _levelStack = new();
    public void BeginLevel(BeginApplicationStructure beginApplicationStructure)
    {
        var newLevel = new VisualContainer(new ApplicationStructureNode(beginApplicationStructure));
        if (CurrentLevel == Visuals.NoContainer)
            Visuals.Containers.Add(newLevel);
        else
            CurrentLevel.Add(newLevel);
        _levelStack.Push(CurrentLevel);
        CurrentLevel = newLevel;
    }

    public void UpdateLevelAttributes(ApplicationStructureAttribute applicationStructureAttribute)
    {
        CurrentLevel.ApsViewModel?.Add(new APSAttributeNode(applicationStructureAttribute));
    }

    public void EndLevel()
    {
        CurrentLevel.UpdateContainerName();
        if (_levelStack.Count > 0)
            CurrentLevel = _levelStack.Pop();
        else
            CurrentLevel = Visuals.NoContainer;
    }

    public void SetExtent(Point lowerLeft, Point upperRight)
    {
        Visuals.VdcExtent = new Rect(lowerLeft, upperRight);

        // CHARACTER HEIGHT: [ISO/IEC 8632-1 8]
        // 1/100 of the length of the longest side of the rectangle defined by default VDC extent
        // NOTE: we cannot do that in SetExtent, since that is the actually calculated height after everything has drawn
        double longestSide = Math.Max(Visuals.VdcExtent.Width, Visuals.VdcExtent.Height);
        double assumedDefaultFontSize = longestSide / 100.0;
        TextAttributes = TextAttributes with { CharacterHeight = assumedDefaultFontSize };
    }

    public void IncreaseBounds(Point point)
    {
        IncreaseBounds(new Rect(point, new Size(1, 1)));
    }
    public void IncreaseBounds(Rect rect)
    {
        if (Visuals.GeometryExtent is { Width: 0, Height: 0 })
        {
            Visuals.GeometryExtent = rect;
        }
        else
        {
            Visuals.GeometryExtent = Visuals.GeometryExtent.Union(rect);
        }
    }

    public void FinalizeText(TextVisual text)
    {
        // this location assumes the default WPF layout of X-right/Y-down (Horizontal-Left/Vertical-Bottom)
        // the CGM equivalent would be Horizontal-Left/Vertical-Top, while the default of Normal/Normal
        // would be something like Left/Baseline instead.
        // [ISO/IEC 8632-1 6.7.3ff]
        var location = text.Location;

        // we just need text dimensions, we don't care about the color here.
        var formattedText = text.CreateFormattedText(textColor: null);
        double textWidth = formattedText.Width;
        switch (TextAttributes.TextAlignment.Horizontal)
        {
            case HorizontalTextAlignment.Normal:
                // Normal depends on Text Path: [ISO/IEC 8632-1 7.7.18]
                //  TP-Right -> Left
                //  TP-Left -> Right
                //  TP-Up -> Center
                //  TP-Down -> Center
                if (TextAttributes.TextPath == TextPathType.Right)
                    goto case HorizontalTextAlignment.Left;
                else if (TextAttributes.TextPath == TextPathType.Left)
                    goto case HorizontalTextAlignment.Right;
                else
                    goto case HorizontalTextAlignment.Center;
            case HorizontalTextAlignment.Left:
                // nothing to do, value is Left-aligned already
                break;
            case HorizontalTextAlignment.Center:
                // calculate the center point based on text width
                location = location.WithX(location.X - (textWidth / 2.0));
                break;
            case HorizontalTextAlignment.Right:
                // shift the location over by the text width
                location = location.WithX(location.X - textWidth);
                break;
            case HorizontalTextAlignment.Continuous:
                // shift contually by the given value
                // this means: assume the total width as 1.0, add that value to the location
                double continuousShift = textWidth * TextAttributes.TextAlignment.HorizontalContinuousAlignment;
                location = location.WithX(location.X + continuousShift);
                break;
            default:
                // should not happen
                break;
        }

        // TODO: is vertical alignment based on character height, or overall text height? (different for multiline text!)
        double textHeight = TextAttributes.CharacterHeight;
        switch (TextAttributes.TextAlignment.Vertical)
        {
            case VerticalTextAlignment.Normal:
                // Normal depends on Text Path: [ISO/IEC 8632-1 7.7.18]
                //  TP-Right -> Baseline
                //  TP-Left -> Baseline
                //  TP-Up -> Baseline
                //  TP-Down -> Top
                // assume we're default left-to-right text path
                if (TextAttributes.TextPath == TextPathType.Down)
                    goto case VerticalTextAlignment.Top;
                else
                    goto case VerticalTextAlignment.Base;
            case VerticalTextAlignment.Top:
            case VerticalTextAlignment.Cap:
                // FIXME: Top is not the same as Cap
                // nothing to do, text is Top-aligned already
                break;
            case VerticalTextAlignment.Half:
                // calculate the center point based on character height
                location = location.WithY(location.Y + (textHeight / 2.0));
                break;
            case VerticalTextAlignment.Base:
            case VerticalTextAlignment.Bottom:
                // FIXME: Bottom is not the same as Base
                // shift the location down by text height
                location = location.WithY(location.Y + textHeight);
                break;
            case VerticalTextAlignment.Continuous:
                // shift contually by the given value
                // this means: assume the total height as 1.0, add that value to the location
                double continuousShift = textWidth * TextAttributes.TextAlignment.VerticalContinuousAlignment;
                location = location.WithY(location.Y + continuousShift);
                break;
            default:
                // should not happen
                break;
        }

        text.Location = location;
    }
}
