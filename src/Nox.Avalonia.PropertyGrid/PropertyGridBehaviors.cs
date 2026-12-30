using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PropertyGridControl = Avalonia.PropertyGrid.Controls.PropertyGrid;

namespace Nox.Avalonia.PropertyGrid;

/// <summary>Keyboard behavior and the search hint of the property grid.</summary>
public static class PropertyGridBehaviors
{
    /// <summary>The placeholder of the search box.</summary>
    public static readonly AttachedProperty<string?> SearchHintProperty =
        AvaloniaProperty.RegisterAttached<PropertyGridControl, PropertyGridControl, string?>("SearchHint");

    public static string? GetSearchHint(PropertyGridControl grid) => grid.GetValue(SearchHintProperty);

    public static void SetSearchHint(PropertyGridControl grid, string? value) => grid.SetValue(SearchHintProperty, value);

    internal static void Attach(PropertyGridControl grid)
    {
        if (GetSearchHint(grid) is { } hint && grid.FindControl<TextBox>("SearchTextBox") is { } search)
        {
            search.PlaceholderText = hint;
        }

        // The text of the focused box when it was entered, for Esc.
        string? before = null;
        grid.AddHandler(InputElement.GotFocusEvent, (_, e) => before = (e.Source as TextBox)?.Text);
        grid.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            // Keys of a popup's box also route through the grid; only the grid's own cells are ours.
            if (e.Source is not TextBox { AcceptsReturn: false } box
                || !grid.IsVisualAncestorOf(box)
                || box.FindAncestorOfType<TableEditor>() is not null)
            {
                return;
            }

            if (e.Key == Key.Escape && before is not null)
            {
                box.Text = before;
                e.Handled = true;
            }
            else if (e.Key is Key.Up or Key.Down && box.FindAncestorOfType<NumericUpDown>() is null)
            {
                Move(grid, box, e.Key == Key.Down ? 1 : -1);
                e.Handled = true;
            }
        }, RoutingStrategies.Tunnel);
    }

    private static void Move(PropertyGridControl grid, Control from, int step)
    {
        var editors = grid.GetVisualDescendants()
            .OfType<Control>()
            .Where(static c => c is TextBox or ComboBox or CheckBox or NumericUpDown && c.IsEffectivelyVisible && c.IsEffectivelyEnabled)
            .Where(static c => c.Name != "SearchTextBox" && c.FindAncestorOfType<NumericUpDown>() is null)
            .ToList();
        var index = editors.IndexOf(from) + step;
        if (index >= 0 && index < editors.Count)
        {
            editors[index].Focus(NavigationMethod.Directional);
        }
    }
}
