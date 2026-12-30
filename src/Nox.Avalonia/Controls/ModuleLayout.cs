using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Metadata;

namespace Nox.Avalonia;

/// <summary>
/// The frame of a module: a panel at the left, the workspace with a dock below it and a panel at the right,
/// with splitters between them. A side without content, or not expanded, takes no room. The sizes follow
/// the splitters, so bind them to keep them; the control saves nothing itself.
/// </summary>
[TemplatePart("PART_Grid", typeof(Grid))]
[TemplatePart("PART_CenterGrid", typeof(Grid))]
public partial class ModuleLayout : TemplatedControl
{
    [GeneratedStyledProperty]
    public partial Control? Left { get; set; }

    /// <summary>The workspace.</summary>
    [Content]
    public Control? Center
    {
        get => GetValue(CenterProperty);
        set => SetValue(CenterProperty, value);
    }

    public static readonly StyledProperty<Control?> CenterProperty =
        AvaloniaProperty.Register<ModuleLayout, Control?>(nameof(Center));

    [GeneratedStyledProperty]
    public partial Control? Right { get; set; }

    /// <summary>The dock under the workspace.</summary>
    [GeneratedStyledProperty]
    public partial Control? Bottom { get; set; }

    [GeneratedStyledProperty(DefaultValue = 240d, DefaultBindingMode = BindingMode.TwoWay)]
    public partial double LeftWidth { get; set; }

    [GeneratedStyledProperty(DefaultValue = 265d, DefaultBindingMode = BindingMode.TwoWay)]
    public partial double RightWidth { get; set; }

    [GeneratedStyledProperty(DefaultValue = 180d, DefaultBindingMode = BindingMode.TwoWay)]
    public partial double BottomHeight { get; set; }

    [GeneratedStyledProperty(DefaultValue = true, DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsLeftExpanded { get; set; }

    [GeneratedStyledProperty(DefaultValue = true, DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsRightExpanded { get; set; }

    [GeneratedStyledProperty(DefaultValue = true, DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsBottomExpanded { get; set; }

    private Side? _left;
    private Side? _right;
    private Side? _bottom;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _left?.Detach();
        _right?.Detach();
        _bottom?.Detach();
        var grid = e.NameScope.Find<Grid>("PART_Grid");
        var center = e.NameScope.Find<Grid>("PART_CenterGrid");
        _left = grid is null ? null : new Side(this, grid.ColumnDefinitions[0], ColumnDefinition.WidthProperty,
            LeftWidthProperty, e.NameScope.Find<Control>("PART_Left"), e.NameScope.Find<Control>("PART_LeftSplitter"));
        _right = grid is null ? null : new Side(this, grid.ColumnDefinitions[4], ColumnDefinition.WidthProperty,
            RightWidthProperty, e.NameScope.Find<Control>("PART_Right"), e.NameScope.Find<Control>("PART_RightSplitter"));
        _bottom = center is null ? null : new Side(this, center.RowDefinitions[2], RowDefinition.HeightProperty,
            BottomHeightProperty, e.NameScope.Find<Control>("PART_Bottom"), e.NameScope.Find<Control>("PART_BottomSplitter"));
        SizeLeft();
        SizeRight();
        SizeBottom();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        // Each side on its own, so a change at one side keeps the size dragged at another.
        var property = change.Property;
        if (property == LeftProperty || property == LeftWidthProperty || property == IsLeftExpandedProperty)
        {
            SizeLeft();
        }
        else if (property == RightProperty || property == RightWidthProperty || property == IsRightExpandedProperty)
        {
            SizeRight();
        }
        else if (property == BottomProperty || property == BottomHeightProperty || property == IsBottomExpandedProperty)
        {
            SizeBottom();
        }
    }

    private void SizeLeft() => _left?.Size(Left is not null && IsLeftExpanded, LeftWidth);

    private void SizeRight() => _right?.Size(Right is not null && IsRightExpanded, RightWidth);

    private void SizeBottom() => _bottom?.Size(Bottom is not null && IsBottomExpanded, BottomHeight);

    // One collapsible side: its column or row, and the size the splitter gives it.
    private sealed class Side
    {
        private readonly ModuleLayout _layout;
        private readonly AvaloniaObject _definition;
        private readonly StyledProperty<GridLength> _length;
        private readonly StyledProperty<double> _size;
        private readonly Control? _panel;
        private readonly Control? _splitter;
        private bool _shown;

        public Side(ModuleLayout layout, AvaloniaObject definition, StyledProperty<GridLength> length,
            StyledProperty<double> size, Control? panel, Control? splitter)
        {
            (_layout, _definition, _length, _size, _panel, _splitter) = (layout, definition, length, size, panel, splitter);
            _definition.PropertyChanged += OnResized;
        }

        public void Detach() => _definition.PropertyChanged -= OnResized;

        public void Size(bool shown, double size)
        {
            _shown = false;
            _definition.SetValue(_length, new GridLength(shown ? size : 0));
            _panel?.IsVisible = shown;
            _splitter?.IsVisible = shown;
            _shown = shown;
        }

        private void OnResized(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (_shown && e.Property == _length && e.NewValue is GridLength { IsAbsolute: true } length)
            {
                _layout.SetCurrentValue(_size, length.Value);
            }
        }
    }
}
