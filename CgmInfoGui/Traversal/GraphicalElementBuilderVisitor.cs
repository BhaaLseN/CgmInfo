using System;
using System.Linq;
using Avalonia;
using CgmInfo.Commands.ApplicationStructureDescriptor;
using CgmInfo.Commands.Attributes;
using CgmInfo.Commands.Delimiter;
using CgmInfo.Commands.Enums;
using CgmInfo.Commands.GraphicalPrimitives;
using CgmInfo.Commands.MetafileDescriptor;
using CgmInfo.Commands.PictureDescriptor;
using CgmInfo.Traversal;
using CgmInfo.Utilities;
using CgmInfoGui.Visuals;
using AvaloniaColor = Avalonia.Media.Color;

namespace CgmInfoGui.Traversal;

public class GraphicalElementBuilderVisitor : CommandVisitor<GraphicalElementContext>
{
    public override void AcceptDelimiterBeginApplicationStructure(BeginApplicationStructure beginApplicationStructure, GraphicalElementContext parameter)
    {
        parameter.BeginLevel(beginApplicationStructure);
    }
    public override void AcceptDelimiterEndApplicationStructure(EndApplicationStructure endApplicationStructure, GraphicalElementContext parameter)
    {
        parameter.EndLevel();
    }
    public override void AcceptApplicationStructureDescriptorAttribute(ApplicationStructureAttribute applicationStructureAttribute, GraphicalElementContext parameter)
    {
        parameter.UpdateLevelAttributes(applicationStructureAttribute);
    }

    public override void AcceptPictureDescriptorVdcExtent(VdcExtent vdcExtent, GraphicalElementContext parameter)
    {
        parameter.SetExtent(vdcExtent.FirstCorner.ToPoint(), vdcExtent.SecondCorner.ToPoint());
        double xDirection = vdcExtent.FirstCorner.X < vdcExtent.SecondCorner.X ? 1 : 1;
        double yDirection = vdcExtent.FirstCorner.Y < vdcExtent.SecondCorner.Y ? -1 : 1;
        parameter.TextAttributes = parameter.TextAttributes with { CharacterOrientation = new MetafileMatrix(xDirection, 0, 0, yDirection, 0, 0) };
        var virtualSpace = new Rect(vdcExtent.FirstCorner.X, vdcExtent.FirstCorner.Y, vdcExtent.SecondCorner.X, vdcExtent.SecondCorner.Y);
        var sx = Math.Sign(virtualSpace.Width);
        var sy = -Math.Sign(virtualSpace.Height);

        var coordinateTransform = new Matrix(sx, 0, 0, sy, virtualSpace.X * (1 - sx), virtualSpace.Y * (1 - sy));

        parameter.FillAttributes = parameter.FillAttributes with { CoordinateTransform = coordinateTransform };
    }

    public override void AcceptMetafileDescriptorVdcType(VdcType vdcType, GraphicalElementContext parameter)
    {
        // metafile defaults if there's no VDC Extent
        if (vdcType.Specification == VdcTypeSpecification.Integer)
            parameter.SetExtent(new(0, 0), new(32767, 32767));
        else if (vdcType.Specification == VdcTypeSpecification.Real)
            parameter.SetExtent(new(0.0, 0.0), new(1.0, 1.0));
    }
    public override void AcceptMetafileDescriptorFontList(FontList fontList, GraphicalElementContext parameter)
    {
        parameter.TextAttributes = parameter.TextAttributes with { FontList = fontList.Fonts.ToArray() };
    }

    public override void AcceptAttributeLineColor(LineColor lineColor, GraphicalElementContext parameter)
    {
        parameter.LineAttributes = parameter.LineAttributes with { Color = lineColor.Color.GetColor() };
    }
    public override void AcceptAttributeLineType(LineType lineType, GraphicalElementContext parameter)
    {
        parameter.LineAttributes = parameter.LineAttributes with { Type = lineType.Index };
    }
    public override void AcceptAttributeLineWidth(LineWidth lineWidth, GraphicalElementContext parameter)
    {
        parameter.LineAttributes = parameter.LineAttributes with { Width = lineWidth.Width };
    }
    public override void AcceptAttributeLineCap(LineCap lineCap, GraphicalElementContext parameter)
    {
        parameter.LineAttributes = parameter.LineAttributes with
        {
            DashCap = lineCap.DashCapIndicator,
            LineCap = lineCap.LineCapIndicator,
        };
    }
    public override void AcceptAttributeLineJoin(LineJoin lineJoin, GraphicalElementContext parameter)
    {
        parameter.LineAttributes = parameter.LineAttributes with { LineJoin = lineJoin.Index };
    }
    public override void AcceptControlMiterLimit(MiterLimit miterLimit, GraphicalElementContext parameter)
    {
        parameter.LineAttributes = parameter.LineAttributes with { MiterLimit = miterLimit.Limit };
        parameter.EdgeAttributes = parameter.EdgeAttributes with { MiterLimit = miterLimit.Limit };
    }

    public override void AcceptAttributeEdgeColor(EdgeColor edgeColor, GraphicalElementContext parameter)
    {
        parameter.EdgeAttributes = parameter.EdgeAttributes with { Color = edgeColor.Color.GetColor() };
    }
    public override void AcceptAttributeEdgeType(EdgeType edgeType, GraphicalElementContext parameter)
    {
        parameter.EdgeAttributes = parameter.EdgeAttributes with { Type = edgeType.Index };
    }
    public override void AcceptAttributeEdgeWidth(EdgeWidth edgeWidth, GraphicalElementContext parameter)
    {
        parameter.EdgeAttributes = parameter.EdgeAttributes with { Width = edgeWidth.Width };
    }
    public override void AcceptAttributeEdgeCap(EdgeCap edgeCap, GraphicalElementContext parameter)
    {
        parameter.EdgeAttributes = parameter.EdgeAttributes with
        {
            DashCap = edgeCap.DashCapIndicator,
            LineCap = edgeCap.EdgeCapIndicator,
        };
    }
    public override void AcceptAttributeEdgeJoin(EdgeJoin edgeJoin, GraphicalElementContext parameter)
    {
        parameter.EdgeAttributes = parameter.EdgeAttributes with { LineJoin = edgeJoin.Index };
    }
    public override void AcceptAttributeEdgeVisibility(EdgeVisibility edgeVisibility, GraphicalElementContext parameter)
    {
        parameter.EdgeAttributes = parameter.EdgeAttributes with { EdgeVisible = edgeVisibility.Visibility == OnOffIndicator.On };
    }

    public override void AcceptAttributeInteriorStyle(InteriorStyle interiorStyle, GraphicalElementContext parameter)
    {
        parameter.FillAttributes = parameter.FillAttributes with { InteriorStyle = interiorStyle.Style };
    }
    public override void AcceptAttributeHatchIndex(HatchIndex hatchIndex, GraphicalElementContext parameter)
    {
        parameter.FillAttributes = parameter.FillAttributes with { HatchIndex = hatchIndex.Index };
    }
    public override void AcceptAttributePatternIndex(PatternIndex patternIndex, GraphicalElementContext parameter)
    {
        parameter.FillAttributes = parameter.FillAttributes with { PatternIndex = patternIndex.Index };
    }
    public override void AcceptAttributePatternSize(PatternSize patternSize, GraphicalElementContext parameter)
    {
        parameter.FillAttributes = parameter.FillAttributes with { PatternSizeHeight = patternSize.Height, PatternSizeWidth = patternSize.Width };
    }
    public override void AcceptAttributePatternTable(PatternTable patternTable, GraphicalElementContext parameter)
    {
        var newTable = parameter.FillAttributes.PatternTable.SetItem(patternTable.Index, patternTable.Colors.ToColorArray(patternTable.Width, patternTable.Height));
        parameter.FillAttributes = parameter.FillAttributes with { PatternTable = newTable };
    }
    public override void AcceptAttributeFillColor(FillColor fillColor, GraphicalElementContext parameter)
    {
        parameter.FillAttributes = parameter.FillAttributes with { FillColor = fillColor.Color.GetColor() };
    }

    public override void AcceptAttributeCharacterExpansionFactor(CharacterExpansionFactor characterExpansionFactor, GraphicalElementContext parameter)
    {
        parameter.TextAttributes = parameter.TextAttributes with { CharacterExpansionFactor = characterExpansionFactor.Factor };
    }
    public override void AcceptAttributeCharacterHeight(CharacterHeight characterHeight, GraphicalElementContext parameter)
    {
        parameter.TextAttributes = parameter.TextAttributes with { CharacterHeight = characterHeight.Height };
    }
    public override void AcceptAttributeCharacterOrientation(CharacterOrientation characterOrientation, GraphicalElementContext parameter)
    {
        parameter.TextAttributes = parameter.TextAttributes with { CharacterOrientation = new MetafileMatrix(characterOrientation.Base.X, characterOrientation.Base.Y, -characterOrientation.Up.X, -characterOrientation.Up.Y, 0, 0) };
    }
    public override void AcceptAttributeCharacterSpacing(CharacterSpacing characterSpacing, GraphicalElementContext parameter)
    {
        parameter.TextAttributes = parameter.TextAttributes with { CharacterSpacing = characterSpacing.AdditionalIntercharacterSpace };
    }
    public override void AcceptAttributeTextColor(TextColor textColor, GraphicalElementContext parameter)
    {
        parameter.TextAttributes = parameter.TextAttributes with { TextColor = textColor.Color.GetColor() };
    }
    public override void AcceptAttributeTextAlignment(TextAlignment textAlignment, GraphicalElementContext parameter)
    {
        parameter.TextAttributes = parameter.TextAttributes with { TextAlignment = textAlignment };
    }
    public override void AcceptAttributeTextPath(TextPath textPath, GraphicalElementContext parameter)
    {
        parameter.TextAttributes = parameter.TextAttributes with { TextPath = textPath.Path };
    }
    public override void AcceptAttributeTextFontIndex(TextFontIndex textFontIndex, GraphicalElementContext parameter)
    {
        parameter.TextAttributes = parameter.TextAttributes with { FontIndex = textFontIndex.Index };
    }

    public override void AcceptGraphicalPrimitivePolyline(Polyline polyline, GraphicalElementContext parameter)
    {
        var line = new LineVisual(polyline.Points.ToPoints(), parameter.LineAttributes);
        foreach (var point in polyline.Points.Select(p => p.ToPoint()))
            parameter.IncreaseBounds(point);
        parameter.Add(line);
    }
    public override void AcceptGraphicalPrimitiveRectangle(Rectangle rectangle, GraphicalElementContext parameter)
    {
        var rectVisual = new RectangleVisual(rectangle.FirstCorner.ToPoint(), rectangle.SecondCorner.ToPoint(), parameter.EdgeAttributes, parameter.FillAttributes);
        parameter.IncreaseBounds(new Rect(rectangle.FirstCorner.ToPoint(), rectangle.SecondCorner.ToPoint()));
        parameter.Add(rectVisual);
    }

    public override void AcceptGraphicalPrimitivePolygon(Polygon polygon, GraphicalElementContext parameter)
    {
        var polygonVisual = new LineVisual(polygon.Points.ToPoints(), parameter.EdgeAttributes, parameter.FillAttributes);
        foreach (var point in polygon.Points.Select(p => p.ToPoint()))
            parameter.IncreaseBounds(point);
        parameter.Add(polygonVisual);
    }

    public override void AcceptGraphicalPrimitiveCircle(Circle circle, GraphicalElementContext parameter)
    {
        var circleVisual = new CircleVisual(circle.Center.ToPoint(), circle.Radius, parameter.EdgeAttributes, parameter.FillAttributes);
        parameter.IncreaseBounds(new Rect(circle.Center.X - circle.Radius, circle.Center.Y - circle.Radius, circle.Radius * 2, circle.Radius * 2));
        parameter.Add(circleVisual);
    }
    public override void AcceptGraphicalPrimitiveCircularArcCenter(CircularArcCenter circularArcCenter, GraphicalElementContext parameter)
    {
        var arcVisual = new ArcVisual(circularArcCenter.Center.ToPoint(), circularArcCenter.Start.ToPoint(), circularArcCenter.End.ToPoint(), circularArcCenter.Radius, ArcCloseType.None, parameter.EdgeAttributes, parameter.FillAttributes);
        parameter.IncreaseBounds(new Rect(circularArcCenter.Center.X - circularArcCenter.Radius, circularArcCenter.Center.Y - circularArcCenter.Radius, circularArcCenter.Radius * 2, circularArcCenter.Radius * 2));
        parameter.Add(arcVisual);
    }
    public override void AcceptGraphicalPrimitiveCircularArcCenterClose(CircularArcCenterClose circularArcCenterClose, GraphicalElementContext parameter)
    {
        var arcVisual = new ArcVisual
            (circularArcCenterClose.Center.ToPoint(),
            circularArcCenterClose.Start.ToPoint(), circularArcCenterClose.End.ToPoint(),
            circularArcCenterClose.Radius, circularArcCenterClose.Closure == ArcClosureType.Chord ? ArcCloseType.Chord : ArcCloseType.Pie,
            parameter.EdgeAttributes, parameter.FillAttributes);
        parameter.IncreaseBounds(new Rect(circularArcCenterClose.Center.X - circularArcCenterClose.Radius, circularArcCenterClose.Center.Y - circularArcCenterClose.Radius, circularArcCenterClose.Radius * 2, circularArcCenterClose.Radius * 2));
        parameter.Add(arcVisual);
    }
    public override void AcceptGraphicalPrimitiveEllipticalArc(EllipticalArc ellipticalArc, GraphicalElementContext parameter)
    {
        var arcVisual = new ArcVisual(
            ellipticalArc.Center.ToPoint(),
            ellipticalArc.FirstConjugateDiameter.ToPoint(), ellipticalArc.SecondConjugateDiameter.ToPoint(),
            ellipticalArc.Start.ToPoint(), ellipticalArc.End.ToPoint(), ArcCloseType.None,
            parameter.EdgeAttributes, parameter.FillAttributes);
        parameter.IncreaseBounds(new Rect(arcVisual.Center.X - arcVisual.RadiusX, arcVisual.Center.Y - arcVisual.RadiusY, arcVisual.RadiusX * 2, arcVisual.RadiusY * 2));
        parameter.Add(arcVisual);
    }
    public override void AcceptGraphicalPrimitiveEllipticalArcClose(EllipticalArcClose ellipticalArcClose, GraphicalElementContext parameter)
    {
        var arcVisual = new ArcVisual(
            ellipticalArcClose.Center.ToPoint(),
            ellipticalArcClose.FirstConjugateDiameter.ToPoint(), ellipticalArcClose.SecondConjugateDiameter.ToPoint(),
            ellipticalArcClose.Start.ToPoint(), ellipticalArcClose.End.ToPoint(), ellipticalArcClose.Closure == ArcClosureType.Chord ? ArcCloseType.Chord : ArcCloseType.Pie,
            parameter.EdgeAttributes, parameter.FillAttributes);
        parameter.IncreaseBounds(new Rect(arcVisual.Center.X - arcVisual.RadiusX, arcVisual.Center.Y - arcVisual.RadiusY, arcVisual.RadiusX * 2, arcVisual.RadiusY * 2));
        parameter.Add(arcVisual);
    }
    public override void AcceptGraphicalPrimitiveEllipse(Ellipse ellipse, GraphicalElementContext parameter)
    {
        var ellipseVisual = new EllipseVisual(ellipse.Center.ToPoint(), ellipse.FirstConjugateDiameter.ToPoint(), ellipse.SecondConjugateDiameter.ToPoint(), parameter.EdgeAttributes, parameter.FillAttributes);
        parameter.IncreaseBounds(new Rect(
            ellipseVisual.Center.X - ellipseVisual.RadiusX, ellipseVisual.Center.Y - ellipseVisual.RadiusY,
            ellipseVisual.RadiusX * 2, ellipseVisual.RadiusY * 2));
        parameter.Add(ellipseVisual);
    }

    public override void AcceptGraphicalPrimitiveText(TextCommand text, GraphicalElementContext parameter)
    {
        var textVisual = new TextVisual(text.Text, text.Position.ToPoint(), parameter.TextAttributes);
        parameter.IncreaseBounds(text.Position.ToPoint());
        if (text.Final == FinalFlag.Final)
            parameter.FinalizeText(textVisual);
        else
            parameter.LastText = textVisual;
        parameter.Add(textVisual);
    }
    public override void AcceptGraphicalPrimitiveAppendText(AppendText appendText, GraphicalElementContext parameter)
    {
        if (parameter.LastText == null)
            return;
        // TODO: actually create two distinct items, because their text attributes might be different
        var textVisual = parameter.LastText;
        textVisual.Text += appendText.Text;
        if (appendText.Final == FinalFlag.Final)
        {
            parameter.LastText = null;
            parameter.FinalizeText(textVisual);
        }
    }
    public override void AcceptGraphicalPrimitiveRestrictedText(RestrictedText restrictedText, GraphicalElementContext parameter)
    {
        var textVisual = new TextVisual(restrictedText.Text, restrictedText.Position.ToPoint(), parameter.TextAttributes);
        parameter.IncreaseBounds(new Rect(restrictedText.Position.ToPoint(), new Size(restrictedText.DeltaWidth, restrictedText.DeltaHeight)));
        if (restrictedText.Final == FinalFlag.Final)
            parameter.FinalizeText(textVisual);
        else
            parameter.LastText = textVisual;
        parameter.Add(textVisual);
    }
}
