using System.Globalization;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Nox.Avalonia.Graph;

/// <summary>A way out of a node that a link is being drawn from.</summary>
public readonly record struct GraphPortRef(string Node, int Port);

/// <summary>A link the maker asked for.</summary>
/// <param name="From">Where it starts.</param>
/// <param name="Target">The node it should lead to, or <see langword="null"/> when dropped on empty space.</param>
/// <param name="At">The point in the graph where it was dropped.</param>
public readonly record struct GraphLinkRequest(GraphPortRef From, string? Target, Point At);

/// <summary>New words for the body of a node, or for one of its answers.</summary>
/// <param name="Node">The node.</param>
/// <param name="Port">The answer, or <see langword="null"/> for the body.</param>
/// <param name="Text">What was typed.</param>
public readonly record struct GraphTextEdit(string Node, int? Port, string Text);

/// <summary>
/// Boxes joined by links, with zoom, scroll and dragging. It draws what it is given and reports what the
/// maker asks for; it changes nothing itself.
/// </summary>
[TemplatePart("PART_Viewport", typeof(Panel))]
public partial class GraphView : TemplatedControl
{
    private const double DragThreshold = 4;

    private readonly Canvas _world = new() { RenderTransformOrigin = RelativePoint.TopLeft };
    private readonly LinkLayer _links;
    private readonly Dictionary<string, (GraphNode Node, Control Box)> _boxes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Point> _places = new(StringComparer.Ordinal);
    private Panel? _viewport;
    private IReadOnlyList<GraphNode> _nodes = [];
    private Vector _offset = new(24, 24);
    private Point _pressedAt;
    private Point _from;
    private Hit? _pressed;
    private bool _panning;
    private bool _dragged;
    private (string Node, Action<bool> End)? _editing;

    public static readonly DirectProperty<GraphView, double> ZoomProperty =
        AvaloniaProperty.RegisterDirect<GraphView, double>(nameof(Zoom), static view => view.Zoom);

    public static readonly DirectProperty<GraphView, bool> IsLinkingProperty =
        AvaloniaProperty.RegisterDirect<GraphView, bool>(nameof(IsLinking), static view => view.IsLinking);

    /// <summary>The boxes to draw.</summary>
    [GeneratedStyledProperty]
    public partial IReadOnlyList<GraphNode>? Nodes { get; set; }

    /// <summary>Where each box stands; one without a place is drawn at the origin.</summary>
    [GeneratedStyledProperty]
    public partial IReadOnlyDictionary<string, Point>? Places { get; set; }

    /// <summary>The selected node.</summary>
    [GeneratedStyledProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string? Selected { get; set; }

    /// <summary>Whether links can be drawn.</summary>
    [GeneratedStyledProperty(DefaultValue = true)]
    public partial bool CanLink { get; set; }

    [GeneratedStyledProperty(DefaultValue = 0.1)]
    public partial double MinZoom { get; set; }

    [GeneratedStyledProperty(DefaultValue = 1.5)]
    public partial double MaxZoom { get; set; }

    /// <summary>Whether a double-click or F2 edits the body of a node or an answer.</summary>
    [GeneratedStyledProperty]
    public partial bool CanEditText { get; set; }

    /// <summary>Lets a body grow with its text; <see cref="TextHeight"/> is then the least it takes.</summary>
    [GeneratedStyledProperty]
    public partial bool IsTextHeightAuto { get; set; }

    [GeneratedStyledProperty(DefaultValue = 24d)]
    public partial double TagsHeight { get; set; }

    /// <summary>What the row that adds a port says.</summary>
    [GeneratedStyledProperty(DefaultValue = "+")]
    public partial string AddPortText { get; set; }

    /// <summary>The accessible name of a heading; {0} is the node id. Without it, the heading itself.</summary>
    [GeneratedStyledProperty]
    public partial string? NodeNameFormat { get; set; }

    /// <summary>The accessible name of a body; {0} is the node id.</summary>
    [GeneratedStyledProperty]
    public partial string? TextNameFormat { get; set; }

    /// <summary>The accessible name of a port; {0} is the node id and {1} the port number, from 1.</summary>
    [GeneratedStyledProperty]
    public partial string? PortNameFormat { get; set; }

    /// <summary>The accessible name of the row that adds a port; {0} is the node id.</summary>
    [GeneratedStyledProperty]
    public partial string? AddPortNameFormat { get; set; }

    [GeneratedStyledProperty(DefaultValue = 270d)]
    public partial double NodeWidth { get; set; }

    [GeneratedStyledProperty(DefaultValue = 30d)]
    public partial double TitleHeight { get; set; }

    [GeneratedStyledProperty(DefaultValue = 60d)]
    public partial double TextHeight { get; set; }

    [GeneratedStyledProperty(DefaultValue = 28d)]
    public partial double PortHeight { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? LinkBrush { get; set; }

    /// <summary>The links of the selected node and the one being drawn.</summary>
    [GeneratedStyledProperty]
    public partial IBrush? AccentBrush { get; set; }

    /// <summary>Creates an empty graph.</summary>
    public GraphView()
    {
        ClipToBounds = true;
        Focusable = true;
        _links = new LinkLayer(this) { IsHitTestVisible = false };
        _world.Children.Add(_links);
        AddHandler(PointerPressedEvent, OnPressed, RoutingStrategies.Bubble, handledEventsToo: true);
        AddHandler(PointerMovedEvent, OnMoved, RoutingStrategies.Bubble, handledEventsToo: true);
        AddHandler(PointerReleasedEvent, OnReleased, RoutingStrategies.Bubble, handledEventsToo: true);
        AddHandler(PointerWheelChangedEvent, OnWheel);
        AddHandler(PointerTouchPadGestureMagnifyEvent, OnMagnify);
        AddHandler(KeyDownEvent, OnKey);
        AddHandler(GotFocusEvent, OnChildFocused);
        Apply();
    }

    /// <summary>Raised when a node is picked, or <see langword="null"/> when the empty space is.</summary>
    public event Action<string?>? NodeSelected;

    /// <summary>Raised when the maker joins a port to a node or to empty space.</summary>
    public event Action<GraphLinkRequest>? LinkRequested;

    /// <summary>Raised when a node was moved and left in its new place.</summary>
    public event Action<string, Point>? NodeMoved;

    /// <summary>Raised when the maker changed the words of a body or an answer.</summary>
    public event Action<GraphTextEdit>? TextEdited;

    /// <summary>Raised when the maker asks a node for one more way out.</summary>
    public event Action<string>? PortRequested;

    /// <summary>Raised when a link starts or stops waiting for its target.</summary>
    public event Action? ArmedChanged;

    /// <summary>Raised when the zoom changed.</summary>
    public event Action? ZoomChanged;

    /// <summary>The current zoom; 1 is full size.</summary>
    public double Zoom { get; private set => SetAndRaise(ZoomProperty, ref field, value); } = 1;

    /// <summary>The port waiting for a click on its target.</summary>
    public GraphPortRef? Armed
    {
        get;
        private set
        {
            var before = IsLinking;
            field = value;
            RaisePropertyChanged(IsLinkingProperty, before, IsLinking);
        }
    }

    /// <summary>Whether a link is waiting for its target.</summary>
    public bool IsLinking => Armed is not null;

    /// <summary>The sizes the boxes are drawn with; pass them to <see cref="GraphLayout.Arrange"/>.</summary>
    public GraphMetrics Metrics => new(NodeWidth, TitleHeight, TextHeight, PortHeight, TagsHeight: TagsHeight)
    {
        MeasureText = IsTextHeightAuto ? MeasureBody : null,
    };

    /// <summary>Draws the nodes at their places. Boxes that did not change are kept.</summary>
    public void Show(IReadOnlyList<GraphNode> nodes, IReadOnlyDictionary<string, Point> places)
    {
        SetCurrentValue(PlacesProperty, places);
        SetCurrentValue(NodesProperty, nodes);
        Draw();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _viewport?.Children.Remove(_world);
        _viewport = e.NameScope.Find<Panel>("PART_Viewport");
        _viewport?.Children.Add(_world);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedProperty)
        {
            Outline(change.GetOldValue<string?>());
            Outline(Selected);
            _links?.InvalidateVisual();
        }
        else if (change.Property == NodesProperty || change.Property == PlacesProperty)
        {
            Draw();
        }
        else if (change.Property == NodeWidthProperty || change.Property == TitleHeightProperty
            || change.Property == TextHeightProperty || change.Property == PortHeightProperty
            || change.Property == AddPortTextProperty || change.Property == CanLinkProperty
            || change.Property == TagsHeightProperty || change.Property == IsTextHeightAutoProperty
            || change.Property == FontSizeProperty || change.Property == FontFamilyProperty)
        {
            _editing?.End(false);
            foreach (var (_, box) in _boxes.Values)
            {
                _world.Children.Remove(box);
            }

            _boxes.Clear();
            Draw();
        }
        else if (change.Property == LinkBrushProperty || change.Property == AccentBrushProperty)
        {
            _links?.InvalidateVisual();
        }
    }

    private void Draw()
    {
        var nodes = Nodes ?? [];
        var places = Places;
        _nodes = nodes;
        var wanted = nodes.Select(static node => node.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var id in _boxes.Keys.Where(id => !wanted.Contains(id)).ToArray())
        {
            EndEditOf(id);
            _world.Children.Remove(_boxes[id].Box);
            _boxes.Remove(id);
            _places.Remove(id);
        }

        foreach (var node in nodes)
        {
            if (!_boxes.TryGetValue(node.Id, out var drawn) || !drawn.Node.SameAs(node))
            {
                if (drawn.Box is not null)
                {
                    EndEditOf(node.Id);
                    _world.Children.Remove(drawn.Box);
                }

                drawn = (node, Box(node));
                _boxes[node.Id] = drawn;
                _world.Children.Add(drawn.Box);
            }

            var place = places?.TryGetValue(node.Id, out var at) == true ? at : default;
            _places[node.Id] = place;
            Canvas.SetLeft(drawn.Box, place.X);
            Canvas.SetTop(drawn.Box, place.Y);
            Outline(node.Id);
        }

        if (
            Armed is { } armed
            && !(_boxes.TryGetValue(armed.Node, out var source) && armed.Port < source.Node.Ports.Length)
        )
        {
            Disarm();
        }

        _links.InvalidateVisual();
    }

    /// <summary>Scrolls and zooms so the whole graph is seen, never above full size.</summary>
    public void Fit()
    {
        if (_places.Count == 0 || Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            return;
        }

        var all = Extent();
        Zoom = Math.Clamp(Math.Min((Bounds.Width - 48) / all.Width, (Bounds.Height - 48) / all.Height), MinZoom, 1);
        _offset = new Vector(24 - (all.X * Zoom), 24 - (all.Y * Zoom));
        Apply();
    }

    /// <summary>Shows the start of the graph at a readable size.</summary>
    public void Home()
    {
        if (_places.Count == 0)
        {
            return;
        }

        var all = Extent();
        var fit = Math.Min((Bounds.Width - 48) / all.Width, (Bounds.Height - 48) / all.Height);
        Zoom = Math.Clamp(fit, 0.75, 1);
        _offset = new Vector(24 - (all.X * Zoom), 24 - (all.Y * Zoom));
        Apply();
    }

    /// <summary>Zooms around the middle of the view.</summary>
    public void ZoomBy(double factor) => ZoomAt(new Point(Bounds.Width / 2, Bounds.Height / 2), factor);

    /// <summary>Scrolls just enough to show a node.</summary>
    public void Reveal(string id)
    {
        if (!_boxes.TryGetValue(id, out var drawn) || Bounds.Width <= 0)
        {
            return;
        }

        var at = _places[id];
        var box = new Rect(
            (at.X * Zoom) + _offset.X,
            (at.Y * Zoom) + _offset.Y,
            NodeWidth * Zoom,
            Metrics.HeightOf(drawn.Node) * Zoom
        );
        var x = box.Right > Bounds.Width ? Bounds.Width - box.Right - 16 : 0;
        x = box.Left + x < 0 ? 16 - box.Left : x;
        var y = box.Bottom > Bounds.Height ? Bounds.Height - box.Bottom - 16 : 0;
        y = box.Top + y < 0 ? 16 - box.Top : y;
        _offset += new Vector(x, y);
        Apply();
    }

    /// <summary>Stops waiting for the target of a link.</summary>
    public void Disarm()
    {
        if (Armed is null)
        {
            return;
        }

        Armed = null;
        _links.Loose = null;
        _links.InvalidateVisual();
        ArmedChanged?.Invoke();
    }

    private Rect Extent()
    {
        var left = _places.Values.Min(static at => at.X);
        var top = _places.Values.Min(static at => at.Y);
        var right = _places.Values.Max(static at => at.X) + NodeWidth;
        var bottom = _places.Max(pair => pair.Value.Y + Metrics.HeightOf(_boxes[pair.Key].Node));
        // Links that go back arrive from above, so the top keeps room for them.
        return new Rect(left, top - 50, right - left, bottom - top + 50);
    }

    private void ZoomAt(Point at, double factor)
    {
        var zoom = Math.Clamp(Zoom * factor, MinZoom, MaxZoom);
        _offset = new Vector(at.X, at.Y) - ((new Vector(at.X, at.Y) - _offset) * (zoom / Zoom));
        Zoom = zoom;
        Apply();
    }

    private void Apply()
    {
        _world.RenderTransform = new MatrixTransform(
            Matrix.CreateScale(Zoom, Zoom) * Matrix.CreateTranslation(_offset)
        );
        ZoomChanged?.Invoke();
    }

    private Point ToWorld(Point at) => new((at.X - _offset.X) / Zoom, (at.Y - _offset.Y) / Zoom);

    private string? NodeAt(Point world)
    {
        foreach (var (id, at) in _places)
        {
            if (new Rect(at.X, at.Y, NodeWidth, Metrics.HeightOf(_boxes[id].Node)).Contains(world))
            {
                return id;
            }
        }

        return null;
    }

    private static Hit? HitOf(object? source)
    {
        for (var visual = source as Visual; visual is not null and not GraphView; visual = visual.GetVisualParent())
        {
            if (visual is Control { Tag: Hit hit })
            {
                return hit;
            }
        }

        return null;
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        var point = e.GetCurrentPoint(this);
        if (InEditor(e.Source)
            || (!point.Properties.IsLeftButtonPressed && !point.Properties.IsMiddleButtonPressed))
        {
            return;
        }

        _dragged = false;
        _pressedAt = point.Position;
        _pressed = point.Properties.IsMiddleButtonPressed ? null : HitOf(e.Source);
        _panning = _pressed is null;
        if (_pressed is { } hit)
        {
            _from = _places.GetValueOrDefault(hit.Node);
        }
        else
        {
            e.Pointer.Capture(this);
            Focus();
        }
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        var at = e.GetPosition(this);
        var held = e.GetCurrentPoint(this).Properties;
        if (!held.IsLeftButtonPressed && !held.IsMiddleButtonPressed)
        {
            _pressed = null;
            _panning = false;
            if (Armed is not null)
            {
                Loose(ToWorld(at));
            }

            return;
        }

        var moved = at - _pressedAt;
        if (!_dragged && Math.Abs(moved.X) < DragThreshold && Math.Abs(moved.Y) < DragThreshold)
        {
            return;
        }

        if (_panning)
        {
            _dragged = true;
            _offset += new Vector(moved.X, moved.Y);
            _pressedAt = at;
            Apply();
        }
        else if (_pressed is { Port: { } port } hit)
        {
            if (CanLink)
            {
                _dragged = true;
                Arm(new GraphPortRef(hit.Node, port));
                Loose(ToWorld(at));
            }
        }
        else if (_pressed is { } box && _boxes.TryGetValue(box.Node, out var drawn))
        {
            _dragged = true;
            var place = _from + (new Point(moved.X, moved.Y) / Zoom);
            _places[box.Node] = place;
            Canvas.SetLeft(drawn.Box, place.X);
            Canvas.SetTop(drawn.Box, place.Y);
            _links.InvalidateVisual();
        }
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        var at = ToWorld(e.GetPosition(this));
        var pressed = _pressed;
        _pressed = null;
        if (_panning)
        {
            _panning = false;
            if (!_dragged && e.InitialPressMouseButton == MouseButton.Left)
            {
                if (Armed is not null)
                {
                    Disarm();
                }
                else
                {
                    NodeSelected?.Invoke(null);
                }
            }

            return;
        }

        if (!_dragged || pressed is not { } hit)
        {
            return;
        }

        if (hit.Port is not null)
        {
            if (Armed is { } from)
            {
                Disarm();
                LinkRequested?.Invoke(new GraphLinkRequest(from, NodeAt(at), at));
            }
        }
        else if (_places.TryGetValue(hit.Node, out var place))
        {
            NodeMoved?.Invoke(hit.Node, place);
        }
    }

    private void Arm(GraphPortRef port)
    {
        if (Armed == port)
        {
            return;
        }

        Armed = port;
        ArmedChanged?.Invoke();
    }

    private void Loose(Point to)
    {
        _links.Loose =
            Armed is { } port && _places.TryGetValue(port.Node, out var from)
                ? (from + new Point(NodeWidth, Metrics.PortOffset(_boxes[port.Node].Node, port.Port)), to)
                : null;
        _links.InvalidateVisual();
    }

    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        if ((e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
        {
            ZoomAt(e.GetPosition(this), e.Delta.Y > 0 ? 1.1 : 1 / 1.1);
        }
        else
        {
            var delta = (e.KeyModifiers & KeyModifiers.Shift) != 0 ? new Vector(e.Delta.Y, e.Delta.X) : e.Delta;
            _offset += delta * 50;
            Apply();
        }

        e.Handled = true;
    }

    private void OnMagnify(object? sender, PointerDeltaEventArgs e)
    {
        ZoomAt(e.GetPosition(this), 1 + e.Delta.X);
        e.Handled = true;
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (InEditor(e.Source))
        {
            return;
        }

        if (e.Key == Key.F2)
        {
            var hit = HitOf(e.Source);
            if ((hit?.Node ?? Selected) is { } edited)
            {
                e.Handled = BeginEdit(edited, hit?.Port);
            }

            return;
        }

        var step = e.Key switch
        {
            Key.Left => new Vector(1, 0),
            Key.Right => new Vector(-1, 0),
            Key.Up => new Vector(0, 1),
            Key.Down => new Vector(0, -1),
            _ => default,
        };

        if (
            step != default
            && (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0
            && Selected is { } id
            && _boxes.TryGetValue(id, out var drawn)
        )
        {
            var place = _places[id] - (new Point(step.X, step.Y) * 20);
            _places[id] = place;
            Canvas.SetLeft(drawn.Box, place.X);
            Canvas.SetTop(drawn.Box, place.Y);
            _links.InvalidateVisual();
            NodeMoved?.Invoke(id, place);
        }
        else if (step != default)
        {
            _offset += step * 60;
            Apply();
        }
        else if (e.Key is Key.Add or Key.OemPlus)
        {
            ZoomBy(1.2);
        }
        else if (e.Key is Key.Subtract or Key.OemMinus)
        {
            ZoomBy(1 / 1.2);
        }
        else if (e.Key is Key.D0 or Key.NumPad0 && (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
        {
            Fit();
        }
        else if (e.Key == Key.Escape && Armed is not null)
        {
            Disarm();
        }
        else
        {
            return;
        }

        e.Handled = true;
    }

    // Tab walks the boxes; one out of view is brought in. A click never scrolls.
    private void OnChildFocused(object? sender, FocusChangedEventArgs e)
    {
        if (e.NavigationMethod == NavigationMethod.Tab && HitOf(e.Source) is { } hit)
        {
            Reveal(hit.Node);
        }
    }

    private void Outline(string? id)
    {
        if (id is not null && _boxes.TryGetValue(id, out var drawn) && drawn.Box is Panel panel && panel.Children[0] is Border border)
        {
            border.Classes.Set("selected", id == Selected);
        }
    }

    private Panel Box(GraphNode node)
    {
        var rows = new StackPanel();
        var title = Row(node.Title, TitleHeight, Named(Describe(NodeNameFormat, node.Title, node.Id), node.Tags), new Hit(node.Id, null));
        title.Classes.Add("title");
        title.Click += (_, _) => Pick(node.Id);
        rows.Children.Add(title);

        if (!node.Tags.IsEmpty)
        {
            var tags = Badges(node.Tags);
            tags.Classes.Add("tags");
            tags.Height = TagsHeight;
            tags.Tag = new Hit(node.Id, null);
            tags.PointerReleased += (_, _) => Pick(node.Id);
            rows.Children.Add(tags);
        }

        var text = new TextBlock
        {
            Text = node.Text,
            Height = Metrics.TextHeightOf(node),
            Classes = { "body" },
            Tag = new Hit(node.Id, null),
        };
        text.Classes.Set("auto", IsTextHeightAuto);
        text.DoubleTapped += (_, e) => e.Handled = BeginEdit(node.Id, null);
        AutomationProperties.SetName(text, Describe(TextNameFormat, node.Text, node.Id));
        ToolTip.SetTip(text, node.Text);
        text.PointerReleased += (_, _) =>
        {
            if (!_dragged)
            {
                Pick(node.Id);
            }
        };
        rows.Children.Add(text);

        for (var index = 0; index < node.Ports.Length; index++)
        {
            var port = new GraphPortRef(node.Id, index);
            var label = node.Ports[index].Text;
            var edited = index;
            var tags = node.Ports[index].Tags;
            var row = Row(label, PortHeight, Named(Describe(PortNameFormat, label, node.Id, index + 1), tags), new Hit(node.Id, index));
            if (!tags.IsEmpty)
            {
                var badges = Badges(tags);
                DockPanel.SetDock(badges, Dock.Right);
                row.ContentTemplate = null;
                row.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                row.Content = new DockPanel
                {
                    Children = { badges, new TextBlock { Text = label, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center } },
                };
            }

            row.DoubleTapped += (_, e) => e.Handled = BeginEdit(node.Id, edited);
            row.Click += (_, _) =>
            {
                if (_dragged)
                {
                    return;
                }

                if (!CanLink)
                {
                    Pick(node.Id);
                }
                else if (Armed == port)
                {
                    Disarm();
                }
                else
                {
                    NodeSelected?.Invoke(node.Id);
                    Arm(port);
                }
            };
            rows.Children.Add(row);
        }

        if (node.CanAddPort)
        {
            var add = Row(AddPortText, PortHeight, Describe(AddPortNameFormat, AddPortText, node.Id), new Hit(node.Id, null));
            add.Classes.Add("add");
            add.Click += (_, _) =>
            {
                if (!_dragged)
                {
                    PortRequested?.Invoke(node.Id);
                }
            };
            rows.Children.Add(add);
        }

        var box = new Panel
        {
            Width = NodeWidth,
            Height = Metrics.HeightOf(node),
            Children = { new Border { Classes = { "node" }, Child = rows, Tag = new Hit(node.Id, null) } },
        };
        if (node.Marked)
        {
            box.Children.Add(new Rectangle { Classes = { "marked" }, IsHitTestVisible = false });
        }

        return box;
    }

    /// <summary>Puts a text box over the body of a node, or over one of its answers.</summary>
    /// <returns>Whether there was something to edit.</returns>
    public bool BeginEdit(string id, int? port = null)
    {
        if (!CanEditText
            || !_boxes.TryGetValue(id, out var drawn)
            || drawn.Box is not Panel { Children: [Border { Child: StackPanel rows }, ..] }
            || (port is { } wanted && (wanted < 0 || wanted >= drawn.Node.Ports.Length)))
        {
            return false;
        }

        _editing?.End(true);
        Disarm();
        var shown = rows.Children.First(child => port is null ? child.Classes.Contains("body") : child.Tag is Hit { Port: { } p } && p == port);
        var before = port is { } index
            ? drawn.Node.Ports[index].EditText ?? drawn.Node.Ports[index].Text
            : drawn.Node.EditText ?? drawn.Node.Text;
        var editor = new TextBox
        {
            Text = before,
            Height = port is null ? Metrics.TextHeightOf(drawn.Node) : PortHeight,
            MinHeight = 0,
            // Shift+Enter breaks a line of a body; an answer is one line.
            AcceptsReturn = port is null,
            TextWrapping = port is null ? TextWrapping.Wrap : TextWrapping.NoWrap,
        };
        AutomationProperties.SetName(editor, AutomationProperties.GetName(shown));

        _editing = (id, End);
        shown.IsVisible = false;
        rows.Children.Insert(rows.Children.IndexOf(shown), editor);
        editor.AddHandler(KeyDownEvent, OnEditorKey, RoutingStrategies.Tunnel);
        editor.LostFocus += (_, _) =>
        {
            // Its own menu takes the focus for a while.
            if (editor.ContextFlyout?.IsOpen != true)
            {
                End(true);
            }
        };
        editor.UpdateLayout();
        editor.Focus();
        editor.SelectAll();
        return true;

        void End(bool commit)
        {
            if (!rows.Children.Contains(editor))
            {
                return;
            }

            var typed = editor.Text ?? string.Empty;
            _editing = null;
            rows.Children.Remove(editor);
            shown.IsVisible = true;
            if (commit && typed != before)
            {
                TextEdited?.Invoke(new GraphTextEdit(id, port, typed));
            }
        }

        void OnEditorKey(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape || (e.Key == Key.Enter && !e.KeyModifiers.HasFlag(KeyModifiers.Shift)))
            {
                e.Handled = true;
                End(e.Key == Key.Enter);
                Focus();
            }
        }
    }

    private void EndEditOf(string id)
    {
        if (_editing is { } editing && editing.Node == id)
        {
            editing.End(false);
        }
    }

    private static bool InEditor(object? source) =>
        source is Visual visual && visual.FindAncestorOfType<TextBox>(includeSelf: true) is not null;

    // How tall a body is when all of its text is shown.
    private double MeasureBody(GraphNode node)
    {
        var padding = this.TryFindResource("NoxGraphTextPadding", out var found) && found is Thickness value ? value : new Thickness(10, 4);
        // Measured by a text block, whose lines are what will be drawn.
        var text = new TextBlock
        {
            Text = node.Text,
            FontFamily = FontFamily,
            FontSize = FontSize,
            Padding = padding,
            // The theme's body text sets its own line height.
            LineHeight = this.TryFindResource("NoxLineHeightBody", out var line) && line is double height ? height : double.NaN,
            TextWrapping = TextWrapping.Wrap,
        };
        // Less the border of the box.
        text.Measure(new Size(Math.Max(1, NodeWidth - 2), double.PositiveInfinity));
        return Math.Max(TextHeight, Math.Ceiling(text.DesiredSize.Height));
    }

    private static StackPanel Badges(IEnumerable<GraphTag> tags)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, ClipToBounds = true, Classes = { "badges" } };
        foreach (var tag in tags)
        {
            var badge = new Badge { Kind = tag.Kind, Value = tag.Text };
            if (tag.Tip is { } tip)
            {
                ToolTip.SetTip(badge, tip);
            }

            row.Children.Add(badge);
        }

        return row;
    }

    private static string Named(string name, IEnumerable<GraphTag> tags) =>
        string.Join(", ", tags.Select(static tag => tag.Text).Prepend(name));

    private static string Describe(string? format, string fallback, string id, int port = 0) =>
        format is null ? fallback : string.Format(CultureInfo.CurrentCulture, format, id, port);

    // A click on a node: the target of a waiting link, or a selection.
    private void Pick(string id)
    {
        if (_dragged)
        {
            return;
        }

        if (Armed is { } from)
        {
            Disarm();
            LinkRequested?.Invoke(new GraphLinkRequest(from, id, _places.GetValueOrDefault(id)));
            return;
        }

        NodeSelected?.Invoke(id);
    }

    private static Button Row(string text, double height, string name, Hit hit)
    {
        var button = new Button
        {
            Content = text,
            Height = height,
            MinHeight = height,
            Classes = { "quiet", "row" },
            ContentTemplate = new FuncDataTemplate<string>((value, _) => new TextBlock
            {
                Text = value,
                TextTrimming = TextTrimming.CharacterEllipsis,
                TextWrapping = TextWrapping.NoWrap,
            }),
            Tag = hit,
        };
        AutomationProperties.SetName(button, name);
        ToolTip.SetTip(button, text);
        return button;
    }

    private readonly record struct Hit(string Node, int? Port);

    private sealed class LinkLayer(GraphView view) : Control
    {
        public (Point From, Point To)? Loose { get; set; }

        public override void Render(DrawingContext context)
        {
            var accent = view.AccentBrush;
            var idle = view.LinkBrush;
            var quiet = new Pen(idle, 2);
            var loud = new Pen(accent, 3);
            var metrics = view.Metrics;
            foreach (var node in view._nodes)
            {
                if (!view._places.TryGetValue(node.Id, out var at))
                {
                    continue;
                }

                for (var port = 0; port < node.Ports.Length; port++)
                {
                    var from = at + new Point(metrics.Width, metrics.PortOffset(node, port));
                    var picked = node.Id == view.Selected;
                    // Square ports, like every corner of the theme.
                    context.FillRectangle((picked ? accent : idle) ?? Brushes.Transparent, new Rect(from.X - 4, from.Y - 4, 8, 8));
                    if (node.Ports[port].Target is { } target && view._places.TryGetValue(target, out var to))
                    {
                        // A link that goes back comes in from above, clear of the links going forward.
                        var back = to.X < from.X;
                        var end = to + (back ? new Point(metrics.Width / 2, 0) : new Point(0, metrics.TitleHeight / 2));
                        Curve(context, from, end, back, picked ? loud : quiet, picked ? accent : idle);
                    }
                }
            }

            if (Loose is { } loose)
            {
                Curve(context, loose.From, loose.To, false, loud, accent);
            }
        }

        private static void Curve(DrawingContext context, Point from, Point to, bool fromAbove, Pen pen, IBrush? head)
        {
            var pull = Math.Clamp(Math.Abs(to.X - from.X) / 2, 60, 220);
            var into = fromAbove ? new Vector(0, 1) : new Vector(1, 0);
            var across = new Vector(-into.Y, into.X);
            var curve = new StreamGeometry();
            using (var path = curve.Open())
            {
                path.BeginFigure(from, false);
                path.CubicBezierTo(from + new Point(fromAbove ? 80 : pull, 0), to - (into * (fromAbove ? 110 : pull)), to);
                path.EndFigure(false);
            }

            context.DrawGeometry(null, pen, curve);
            var arrow = new StreamGeometry();
            using (var path = arrow.Open())
            {
                path.BeginFigure(to, true);
                path.LineTo(to - (into * 11) + (across * 6));
                path.LineTo(to - (into * 11) - (across * 6));
                path.EndFigure(true);
            }

            context.DrawGeometry(head, null, arrow);
        }
    }
}
