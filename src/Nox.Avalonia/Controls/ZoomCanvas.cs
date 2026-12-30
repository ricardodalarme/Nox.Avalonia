using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Nox.Avalonia;

/// <summary>A well that pans and zooms its content, with an option bar and an optional grid.</summary>
[TemplatePart("PART_Well", typeof(Panel))]
[TemplatePart("PART_World", typeof(Control))]
public partial class ZoomCanvas : ContentControl
{
    [GeneratedStyledProperty(DefaultValue = 1d, DefaultBindingMode = BindingMode.TwoWay)]
    public partial double Zoom { get; set; }

    [GeneratedStyledProperty(DefaultValue = 0.1)]
    public partial double MinZoom { get; set; }

    [GeneratedStyledProperty(DefaultValue = 8d)]
    public partial double MaxZoom { get; set; }

    [GeneratedStyledProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial Vector Offset { get; set; }

    [GeneratedStyledProperty]
    public partial bool ShowGrid { get; set; }

    /// <summary>Whether the grid is drawn over the content, under the overlay.</summary>
    [GeneratedStyledProperty]
    public partial bool IsGridOnTop { get; set; }

    /// <summary>The controls of the option bar, before the zoom buttons.</summary>
    public AvaloniaList<Control> Actions { get; } = [];

    /// <summary>The grid cell in content units.</summary>
    [GeneratedStyledProperty(DefaultValue = 22d)]
    public partial double GridSize { get; set; }

    /// <summary>Drawn over the content with the same pan and zoom, such as the selection.</summary>
    [GeneratedStyledProperty]
    public partial Control? Overlay { get; set; }

    [GeneratedStyledProperty]
    public partial string? Title { get; set; }

    [GeneratedStyledProperty]
    public partial string? FitText { get; set; }

    [GeneratedStyledProperty]
    public partial string? ZoomInText { get; set; }

    [GeneratedStyledProperty]
    public partial string? ZoomOutText { get; set; }

    [GeneratedStyledProperty(DefaultValue = true)]
    public partial bool ShowOptionBar { get; set; }

    private Panel? _well;
    private Control? _world;
    private Control? _overlayWorld;
    private ZoomGrid? _grid;
    private Point? _panFrom;
    private bool _space;

    /// <summary>Zooms around the middle of the view.</summary>
    public void ZoomBy(double factor) => ZoomAt(new Point((_well?.Bounds.Width ?? 0) / 2, (_well?.Bounds.Height ?? 0) / 2), factor);

    /// <summary>Scrolls and zooms so the whole content is seen.</summary>
    public void Fit()
    {
        if (_well is null || Content is not Control content || content.Bounds.Width <= 0 || content.Bounds.Height <= 0)
        {
            return;
        }

        var view = _well.Bounds.Size;
        var zoom = Math.Clamp(Math.Min(view.Width / content.Bounds.Width, view.Height / content.Bounds.Height), MinZoom, MaxZoom);
        Zoom = zoom;
        Offset = new Vector((view.Width - content.Bounds.Width * zoom) / 2, (view.Height - content.Bounds.Height * zoom) / 2);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _well = e.NameScope.Find<Panel>("PART_Well");
        _world = e.NameScope.Find<Control>("PART_World");
        _overlayWorld = e.NameScope.Find<Control>("PART_OverlayWorld");
        _grid = e.NameScope.Find<ZoomGrid>("PART_Grid");
        _grid?.ZIndex = IsGridOnTop ? 1 : -1;
        e.NameScope.Find<Button>("PART_FitButton")?.AddHandler(Button.ClickEvent, (object? _, RoutedEventArgs _) => Fit());
        e.NameScope.Find<Button>("PART_ZoomInButton")?.AddHandler(Button.ClickEvent, (object? _, RoutedEventArgs _) => ZoomBy(1.25));
        e.NameScope.Find<Button>("PART_ZoomOutButton")?.AddHandler(Button.ClickEvent, (object? _, RoutedEventArgs _) => ZoomBy(1 / 1.25));
        if (_well is not null)
        {
            _well.PointerPressed += OnWellPressed;
            _well.PointerMoved += OnWellMoved;
            _well.PointerReleased += OnWellReleased;
            _well.PointerWheelChanged += OnWheel;
        }

        Apply();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ZoomProperty || change.Property == OffsetProperty || change.Property == GridSizeProperty)
        {
            Apply();
        }
        else if (change.Property == IsGridOnTopProperty)
        {
            _grid?.ZIndex = IsGridOnTop ? 1 : -1;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
        {
            return;
        }

        var command = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        switch (e.Key)
        {
            case Key.Left: Offset += new Vector(40, 0); break;
            case Key.Right: Offset -= new Vector(40, 0); break;
            case Key.Up: Offset += new Vector(0, 40); break;
            case Key.Down: Offset -= new Vector(0, 40); break;
            case Key.OemPlus or Key.Add when command: ZoomBy(1.25); break;
            case Key.OemMinus or Key.Subtract when command: ZoomBy(1 / 1.25); break;
            case Key.D0 or Key.NumPad0 when command: Fit(); break;
            case Key.Space: _space = true; break;
            default: return;
        }

        e.Handled = true;
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.Key == Key.Space)
        {
            _space = false;
        }
    }

    private void Apply()
    {
        var transform = new MatrixTransform(Matrix.CreateScale(Zoom, Zoom) * Matrix.CreateTranslation(Offset));
        _world?.RenderTransform = transform;
        _overlayWorld?.RenderTransform = transform;
        _grid?.Set(GridSize * Zoom, Offset);
    }

    private void ZoomAt(Point at, double factor)
    {
        var zoom = Math.Clamp(Zoom * factor, MinZoom, MaxZoom);
        Offset = new Vector(at.X, at.Y) - (new Vector(at.X, at.Y) - Offset) * (zoom / Zoom);
        Zoom = zoom;
    }

    private void OnWellPressed(object? sender, PointerPressedEventArgs e)
    {
        Focus();
        var point = e.GetCurrentPoint(_well);
        if (point.Properties.IsMiddleButtonPressed || (_space && point.Properties.IsLeftButtonPressed))
        {
            _panFrom = point.Position;
            e.Pointer.Capture(_well);
            e.Handled = true;
        }
    }

    private void OnWellMoved(object? sender, PointerEventArgs e)
    {
        if (_panFrom is { } from)
        {
            var at = e.GetPosition(_well);
            Offset += new Vector(at.X - from.X, at.Y - from.Y);
            _panFrom = at;
        }
    }

    private void OnWellReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_panFrom is not null)
        {
            _panFrom = null;
            e.Pointer.Capture(null);
        }
    }

    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        if ((e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
        {
            ZoomAt(e.GetPosition(_well), e.Delta.Y > 0 ? 1.1 : 1 / 1.1);
        }
        else
        {
            var delta = (e.KeyModifiers & KeyModifiers.Shift) != 0 ? new Vector(e.Delta.Y, e.Delta.X) : e.Delta;
            Offset += delta * 50;
        }

        e.Handled = true;
    }
}

/// <summary>Grid lines that follow the pan and zoom of a <see cref="ZoomCanvas"/>.</summary>
public class ZoomGrid : Control
{
    public static readonly StyledProperty<IBrush?> StrokeProperty = AvaloniaProperty.Register<ZoomGrid, IBrush?>(nameof(Stroke));

    private double _cell;
    private Vector _offset;

    static ZoomGrid() => AffectsRender<ZoomGrid>(StrokeProperty);

    public IBrush? Stroke
    {
        get => GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    internal void Set(double cell, Vector offset)
    {
        (_cell, _offset) = (cell, offset);
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (_cell < 4)
        {
            return;
        }

        var pen = new Pen(Stroke);
        for (var x = (_offset.X % _cell + _cell) % _cell; x < Bounds.Width; x += _cell)
        {
            context.DrawLine(pen, new Point(Math.Floor(x) + 0.5, 0), new Point(Math.Floor(x) + 0.5, Bounds.Height));
        }

        for (var y = (_offset.Y % _cell + _cell) % _cell; y < Bounds.Height; y += _cell)
        {
            context.DrawLine(pen, new Point(0, Math.Floor(y) + 0.5), new Point(Bounds.Width, Math.Floor(y) + 0.5));
        }
    }
}
