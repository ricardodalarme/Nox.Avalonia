using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace Nox.Avalonia;

/// <summary>
/// A bar of commands. It is one Tab stop with arrows moving inside, and what does not fit moves into a
/// menu behind a chevron.
/// </summary>
[PseudoClasses(":horizontal", ":vertical", ":overflow")]
[TemplatePart("PART_OverflowButton", typeof(Button))]
public partial class Toolbar : ItemsControl
{
    [GeneratedStyledProperty(DefaultValue = Orientation.Horizontal)]
    public partial Orientation Orientation { get; set; }

    /// <summary>The accessible name of the overflow button.</summary>
    [GeneratedStyledProperty]
    public partial string? OverflowText { get; set; }

    private Button? _overflow;

    public Toolbar()
    {
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Once);
        AddHandler(KeyDownEvent, OnArrow, RoutingStrategies.Tunnel);
        UpdatePseudoClasses();
    }

    internal void SetOverflow(bool overflow) => PseudoClasses.Set(":overflow", overflow);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_overflow is not null)
        {
            _overflow.Click -= OnOverflow;
        }

        _overflow = e.NameScope.Find<Button>("PART_OverflowButton");
        if (_overflow is not null)
        {
            _overflow.Click += OnOverflow;
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == OrientationProperty)
        {
            UpdatePseudoClasses();
        }
    }

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":horizontal", Orientation == Orientation.Horizontal);
        PseudoClasses.Set(":vertical", Orientation == Orientation.Vertical);
    }

    private ToolbarPanel? Panel => this.GetVisualDescendants().OfType<ToolbarPanel>().FirstOrDefault();

    private void OnArrow(object? sender, KeyEventArgs e)
    {
        var back = Orientation == Orientation.Horizontal ? Key.Left : Key.Up;
        var forward = Orientation == Orientation.Horizontal ? Key.Right : Key.Down;
        if ((e.Key != back && e.Key != forward) || e.Source is TextBox || Panel is not { } panel)
        {
            return;
        }

        var stops = panel.Children.Where(c => !panel.Hidden.Contains(c))
            .SelectMany(static c => c.GetSelfAndVisualDescendants())
            .OfType<InputElement>()
            .Where(static c => c is { Focusable: true, IsEffectivelyEnabled: true, IsEffectivelyVisible: true })
            .ToList();
        var index = stops.IndexOf((InputElement)e.Source!);
        if (index < 0)
        {
            return;
        }

        stops[(index + (e.Key == forward ? 1 : stops.Count - 1)) % stops.Count].Focus(NavigationMethod.Directional);
        e.Handled = true;
    }

    // A command is usually an icon next to a text, so the name may be inside the content.
    private static string? Label(Button button) =>
        AutomationProperties.GetName(button)
        ?? ToolTip.GetTip(button) as string
        ?? button.Content as string
        ?? (button.Content as ILogical)?.GetSelfAndLogicalDescendants().OfType<TextBlock>().FirstOrDefault()?.Text;

    private void OnOverflow(object? sender, RoutedEventArgs e)
    {
        if (Panel is not { } panel || _overflow is null)
        {
            return;
        }

        var menu = new MenuFlyout { Placement = PlacementMode.BottomEdgeAlignedRight };
        foreach (var button in panel.Hidden.OfType<Button>())
        {
            var item = new MenuItem
            {
                Header = Label(button),
                IsEnabled = button.IsEffectivelyEnabled,
                IsChecked = button is ToggleButton { IsChecked: true },
            };
            item.Click += (_, _) =>
            {
                if (button is ToggleButton toggle)
                {
                    toggle.IsChecked = toggle.IsChecked != true;
                }

                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (button.Command?.CanExecute(button.CommandParameter) == true)
                {
                    button.Command.Execute(button.CommandParameter);
                }
            };
            menu.Items.Add(item);
        }

        menu.ShowAt(_overflow);
    }
}

/// <summary>Lays out a toolbar in one line and leaves out what does not fit.</summary>
public class ToolbarPanel : Panel
{
    public static readonly StyledProperty<Orientation> OrientationProperty =
        StackPanel.OrientationProperty.AddOwner<ToolbarPanel>();

    public static readonly StyledProperty<double> SpacingProperty =
        StackPanel.SpacingProperty.AddOwner<ToolbarPanel>();

    static ToolbarPanel() => AffectsMeasure<ToolbarPanel>(OrientationProperty, SpacingProperty);

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    internal HashSet<Control> Hidden { get; } = [];

    protected override Size MeasureOverride(Size availableSize)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        double length = 0, thickness = 0;
        foreach (var child in Children)
        {
            child.Measure(horizontal ? availableSize.WithWidth(double.PositiveInfinity) : availableSize.WithHeight(double.PositiveInfinity));
            var size = child.DesiredSize;
            length += (length > 0 ? Spacing : 0) + (horizontal ? size.Width : size.Height);
            thickness = Math.Max(thickness, horizontal ? size.Height : size.Width);
        }

        length = Math.Min(length, horizontal ? availableSize.Width : availableSize.Height);
        return horizontal ? new Size(length, thickness) : new Size(thickness, length);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var room = horizontal ? finalSize.Width : finalSize.Height;
        Hidden.Clear();
        double at = 0;
        foreach (var child in Children)
        {
            var size = horizontal ? child.DesiredSize.Width : child.DesiredSize.Height;
            if (Hidden.Count > 0 || at + size > room + 0.5)
            {
                Hidden.Add(child);
                // Out of the clipped bounds: hiding it would start another layout pass.
                child.Arrange(new Rect(horizontal ? room + 10000 : 0, horizontal ? 0 : room + 10000, child.DesiredSize.Width, child.DesiredSize.Height));
                continue;
            }

            child.Arrange(horizontal ? new Rect(at, 0, size, finalSize.Height) : new Rect(0, at, finalSize.Width, size));
            at += size + Spacing;
        }

        this.FindAncestorOfType<Toolbar>()?.SetOverflow(Hidden.Count > 0);
        return finalSize;
    }
}
