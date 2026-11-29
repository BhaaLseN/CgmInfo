using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CgmInfoGui.Visuals;

namespace CgmInfoGui.Controls;

public class VisualCanvas : ItemsControl
{
    public static readonly StyledProperty<Rect> VdcExtentProperty =
        AvaloniaProperty.Register<VisualCanvas, Rect>(nameof(VdcExtent));
    public static readonly StyledProperty<Rect> GeometryExtentProperty =
        AvaloniaProperty.Register<VisualCanvas, Rect>(nameof(GeometryExtent));

    public static readonly StyledProperty<Brush> VdcExtentBrushProperty =
        AvaloniaProperty.Register<VisualCanvas, Brush>(nameof(VdcExtentBrush));
    public static readonly StyledProperty<Pen> VdcExtentPenProperty =
        AvaloniaProperty.Register<VisualCanvas, Pen>(nameof(VdcExtentPen), defaultValue: new Pen(Brushes.Red, 1));
    public static readonly StyledProperty<Brush> GeometryExtentBrushProperty =
        AvaloniaProperty.Register<VisualCanvas, Brush>(nameof(GeometryExtentBrush));
    public static readonly StyledProperty<Pen> GeometryExtentPenProperty =
        AvaloniaProperty.Register<VisualCanvas, Pen>(nameof(GeometryExtentPen), defaultValue: new Pen(Brushes.Green, 1));

    public Brush VdcExtentBrush
    {
        get { return GetValue(VdcExtentBrushProperty); }
        set { SetValue(VdcExtentBrushProperty, value); }
    }
    public Pen VdcExtentPen
    {
        get { return GetValue(VdcExtentPenProperty); }
        set { SetValue(VdcExtentPenProperty, value); }
    }

    public Brush GeometryExtentBrush
    {
        get { return GetValue(GeometryExtentBrushProperty); }
        set { SetValue(GeometryExtentBrushProperty, value); }
    }
    public Pen GeometryExtentPen
    {
        get { return GetValue(GeometryExtentPenProperty); }
        set { SetValue(GeometryExtentPenProperty, value); }
    }

    public Rect VdcExtent
    {
        get { return GetValue(VdcExtentProperty); }
        set { SetValue(VdcExtentProperty, value); }
    }

    public Rect GeometryExtent
    {
        get { return GetValue(GeometryExtentProperty); }
        set { SetValue(GeometryExtentProperty, value); }
    }

    private VisualBase[]? _visuals;
    private bool _needsRedraw = true;

    public VisualCanvas()
    {
        ResetSize();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ItemsSourceProperty)
            OnItemsSourceChanged(change);
        else if (change.Property == VdcExtentProperty)
            OnVdcExtentChanged(change);
        else if (change.Property == GeometryExtentProperty)
            OnGeometryExtentChanged(change);
    }
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is not VisualRoot vm)
            return;

        UpdateVisuals(vm.Visuals);
    }
    protected virtual void OnItemsSourceChanged(AvaloniaPropertyChangedEventArgs args)
    {
        ResetSize();

        if (args.NewValue is List<VisualBase> newList)
        {
            UpdateVisuals(newList);
        }
    }
    protected virtual void OnVdcExtentChanged(AvaloniaPropertyChangedEventArgs args)
    {
        if (args.NewValue is Rect newExtent)
        {
            UpdateSize(newExtent);
        }
    }

    private void ResetSize()
    {
        // avoid having NaN so the re-calculation can do its job
        Height = Width = 1;
    }
    private void UpdateSize(Rect newExtent)
    {
        // TODO: does this even make sense with visuals and coordinates below zero?
        double heightPos = Math.Max(newExtent.Top, 0) + newExtent.Height;
        double widthPos = Math.Max(newExtent.Left, 0) + newExtent.Width;
        const double margin = 50d;

        if (heightPos > Height - margin)
            Height = heightPos + margin;
        if (widthPos > Width - margin)
            Width = widthPos + margin;
    }

    protected virtual void OnGeometryExtentChanged(AvaloniaPropertyChangedEventArgs args)
    {
        if (args.NewValue is Rect newExtent)
        {
            UpdateSize(newExtent);
        }
    }
    private void UpdateVisuals(IEnumerable<VisualBase> list)
    {
        if (_visuals is not null)
        {
            foreach (var visual in _visuals.Where(v => v.ParentContainer is not null))
                visual.ParentContainer!.PropertyChanged -= VisualParentContainer_PropertyChanged;
        }

        _visuals = [.. list];
        foreach (var visual in _visuals.Where(v => v.ParentContainer is not null))
            visual.ParentContainer!.PropertyChanged += VisualParentContainer_PropertyChanged;

        _needsRedraw = true;
        InvalidateVisual();
    }
    private void VisualParentContainer_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(VisualContainer.IsVisible))
            InvalidateVisual();
    }
    private void DrawVisuals()
    {
        if (!_needsRedraw || _visuals is null)
            return;

        _needsRedraw = false;
        Items.Clear();
        var visualContext = new VisualContext(VdcExtent);
        foreach (var item in _visuals)
        {
            var drawingVisual = new DrawingGroup();
            // TODO: do we need to remember the original visual?
            using (var context = drawingVisual.Open())
                item.DrawTo(context, visualContext);
            Items.Add(new DrawingVisual(item, drawingVisual));
        }
    }

    public override void Render(DrawingContext drawingContext)
    {
        // NOTE: VdcExtent is a Rect for convenience. its X/Y (and therefore Left/Top) actually represent the first corner of the VDC (0, 0).
        //       they need not represent the top-most point nor the left-most point.
        //       Height and Width can be negative if the coordinate space faces the other way (which is simply the distance to the second corner of the VDC).
        var coordinateSpace = VdcExtent;
        double metaHeight = Math.Abs(coordinateSpace.Height);
        // Step 1: move drawing so minY = 0
        var normalize = Matrix.CreateTranslation(-coordinateSpace.X, -coordinateSpace.Y);
        // Step 2: flip Y
        var flip = Matrix.CreateScale(Math.Sign(coordinateSpace.Width), -Math.Sign(coordinateSpace.Height));
        // Step 3: move drawing down by metaHeight
        var translate = Matrix.CreateTranslation(0, metaHeight);
        var rootTransform = normalize * flip * translate;

        using var _ = drawingContext.PushTransform(rootTransform);

        // paper is drawn in local space.
        var paperBrush = new SolidColorBrush(VisualBase.GetBackgroundColor());
        var paperSize = VdcExtent;
        // visible geometry fallback in case there's no discernible paper size.
        // this should be a default from the metafile instead (if missing), but I feel like there should always be something in the back.
        if (paperSize.Width == 0 || paperSize.Height == 0)
            paperSize = GeometryExtent;
        drawingContext.FillRectangle(paperBrush, paperSize.Normalize());

        DrawVisuals();

        foreach (var item in Items.OfType<DrawingVisual>().Where(v => v.Visual.ParentContainer?.IsVisible != false))
            item.Drawing.Draw(drawingContext);

        drawingContext.DrawRectangle(VdcExtentBrush, VdcExtentPen, VdcExtent);
        drawingContext.DrawRectangle(GeometryExtentBrush, GeometryExtentPen, GeometryExtent);
        base.Render(drawingContext);
    }

    private record class DrawingVisual(VisualBase Visual, DrawingGroup Drawing);
}
