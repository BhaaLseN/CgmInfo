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
        parameter.TextAttributes.CharacterOrientation = new MetafileMatrix(xDirection, 0, 0, yDirection, 0, 0);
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
        parameter.TextAttributes.FontList = fontList.Fonts.ToArray();
    }

    public override void AcceptAttributeLineColor(LineColor lineColor, GraphicalElementContext parameter)
    {
        parameter.LineAttributes.LineColor = lineColor.Color.GetColor();
    }
    public override void AcceptAttributeLineType(LineType lineType, GraphicalElementContext parameter)
    {
        parameter.LineAttributes.LineType = lineType.Index;
    }
    public override void AcceptAttributeLineWidth(LineWidth lineWidth, GraphicalElementContext parameter)
    {
        parameter.LineAttributes.LineWidth = lineWidth.Width;
    }
    public override void AcceptAttributeLineCap(LineCap lineCap, GraphicalElementContext parameter)
    {
        parameter.LineAttributes.DashCap = lineCap.DashCapIndicator;
        parameter.LineAttributes.LineCap = lineCap.LineCapIndicator;
    }
    public override void AcceptAttributeLineJoin(LineJoin lineJoin, GraphicalElementContext parameter)
    {
        parameter.LineAttributes.LineJoin = lineJoin.Index;
    }
    public override void AcceptControlMiterLimit(MiterLimit miterLimit, GraphicalElementContext parameter)
    {
        parameter.LineAttributes.MiterLimit = miterLimit.Limit;
    }

    public override void AcceptAttributeCharacterExpansionFactor(CharacterExpansionFactor characterExpansionFactor, GraphicalElementContext parameter)
    {
        parameter.TextAttributes.CharacterExpansionFactor = characterExpansionFactor.Factor;
    }
    public override void AcceptAttributeCharacterHeight(CharacterHeight characterHeight, GraphicalElementContext parameter)
    {
        parameter.TextAttributes.CharacterHeight = characterHeight.Height;
    }
    public override void AcceptAttributeCharacterOrientation(CharacterOrientation characterOrientation, GraphicalElementContext parameter)
    {
        parameter.TextAttributes.CharacterOrientation = new MetafileMatrix(characterOrientation.Base.X, characterOrientation.Base.Y, -characterOrientation.Up.X, -characterOrientation.Up.Y, 0, 0);
    }
    public override void AcceptAttributeCharacterSpacing(CharacterSpacing characterSpacing, GraphicalElementContext parameter)
    {
        parameter.TextAttributes.CharacterSpacing = characterSpacing.AdditionalIntercharacterSpace;
    }
    public override void AcceptAttributeTextColor(TextColor textColor, GraphicalElementContext parameter)
    {
        parameter.TextAttributes.TextColor = textColor.Color.GetColor();
    }
    public override void AcceptAttributeTextAlignment(TextAlignment textAlignment, GraphicalElementContext parameter)
    {
        parameter.TextAttributes.TextAlignment = textAlignment;
    }
    public override void AcceptAttributeTextPath(TextPath textPath, GraphicalElementContext parameter)
    {
        parameter.TextAttributes.TextPath = textPath.Path;
    }
    public override void AcceptAttributeTextFontIndex(TextFontIndex textFontIndex, GraphicalElementContext parameter)
    {
        parameter.TextAttributes.FontIndex = textFontIndex.Index;
    }

    public override void AcceptGraphicalPrimitivePolyline(Polyline polyline, GraphicalElementContext parameter)
    {
        var line = new LineVisual(polyline.Points.ToPoints(), parameter.LineAttributes.GetPen);
        foreach (var point in polyline.Points.Select(p => p.ToPoint()))
            parameter.IncreaseBounds(point);
        parameter.Add(line);
    }
    public override void AcceptGraphicalPrimitiveRectangle(Rectangle rectangle, GraphicalElementContext parameter)
    {
        var rectVisual = new RectangleVisual(rectangle.FirstCorner.ToPoint(), rectangle.SecondCorner.ToPoint());
        parameter.IncreaseBounds(new Rect(rectangle.FirstCorner.ToPoint(), rectangle.SecondCorner.ToPoint()));
        parameter.Add(rectVisual);
    }

    public override void AcceptGraphicalPrimitivePolygon(Polygon polygon, GraphicalElementContext parameter)
    {
        var polygonVisual = new LineVisual(polygon.Points.ToPoints(), parameter.LineAttributes.GetPen, isClosed: true);
        foreach (var point in polygon.Points.Select(p => p.ToPoint()))
            parameter.IncreaseBounds(point);
        parameter.Add(polygonVisual);
    }

    public override void AcceptGraphicalPrimitiveCircle(Circle circle, GraphicalElementContext parameter)
    {
        var circleVisual = new CircleVisual(circle.Center.ToPoint(), circle.Radius);
        parameter.IncreaseBounds(new Rect(circle.Center.X - circle.Radius, circle.Center.Y - circle.Radius, circle.Radius * 2, circle.Radius * 2));
        parameter.Add(circleVisual);
    }
    public override void AcceptGraphicalPrimitiveCircularArcCenter(CircularArcCenter circularArcCenter, GraphicalElementContext parameter)
    {
        var arcVisual = new ArcVisual(circularArcCenter.Center.ToPoint(), circularArcCenter.Start.ToPoint(), circularArcCenter.End.ToPoint(), circularArcCenter.Radius);
        parameter.IncreaseBounds(new Rect(circularArcCenter.Center.X - circularArcCenter.Radius, circularArcCenter.Center.Y - circularArcCenter.Radius, circularArcCenter.Radius * 2, circularArcCenter.Radius * 2));
        parameter.Add(arcVisual);
    }
    public override void AcceptGraphicalPrimitiveEllipticalArc(EllipticalArc ellipticalArc, GraphicalElementContext parameter)
    {
        var arcVisual = new ArcVisual(
            ellipticalArc.Center.ToPoint(),
            ellipticalArc.FirstConjugateDiameter.ToPoint(), ellipticalArc.SecondConjugateDiameter.ToPoint(),
            ellipticalArc.Start.ToPoint(), ellipticalArc.End.ToPoint());
        parameter.IncreaseBounds(new Rect(arcVisual.Center.X - arcVisual.RadiusX, arcVisual.Center.Y - arcVisual.RadiusY, arcVisual.RadiusX * 2, arcVisual.RadiusY * 2));
        parameter.Add(arcVisual);
    }
    public override void AcceptGraphicalPrimitiveEllipse(Ellipse ellipse, GraphicalElementContext parameter)
    {
        var ellipseVisual = new EllipseVisual(ellipse.Center.ToPoint(), ellipse.FirstConjugateDiameter.ToPoint(), ellipse.SecondConjugateDiameter.ToPoint());
        parameter.IncreaseBounds(new Rect(
            ellipseVisual.Center.X - ellipseVisual.RadiusX, ellipseVisual.Center.Y - ellipseVisual.RadiusY,
            ellipseVisual.RadiusX * 2, ellipseVisual.RadiusY * 2));
        parameter.Add(ellipseVisual);
    }

    public override void AcceptGraphicalPrimitiveText(TextCommand text, GraphicalElementContext parameter)
    {
        var textVisual = new TextVisual(text.Text, text.Position.ToPoint(), parameter.TextAttributes.GetFontFamily(), parameter.TextAttributes.GetFontSize(), parameter.TextAttributes.TextColor, parameter.TextAttributes.CharacterOrientation);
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
        var textVisual = new TextVisual(restrictedText.Text, restrictedText.Position.ToPoint(), parameter.TextAttributes.GetFontFamily(), parameter.TextAttributes.GetFontSize(), parameter.TextAttributes.TextColor, parameter.TextAttributes.CharacterOrientation);
        parameter.IncreaseBounds(new Rect(restrictedText.Position.ToPoint(), new Size(restrictedText.DeltaWidth, restrictedText.DeltaHeight)));
        if (restrictedText.Final == FinalFlag.Final)
            parameter.FinalizeText(textVisual);
        else
            parameter.LastText = textVisual;
        parameter.Add(textVisual);
    }
}
