using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.PropertyGrid.Controls;
using Avalonia.VisualTree;
using PropertyGridControl = Avalonia.PropertyGrid.Controls.PropertyGrid;

namespace Nox.Avalonia.PropertyGrid;

/// <summary>
/// Places the cells of a property grid as they are created. The library builds them in code with margins
/// and columns that no style can change: here they get the compact rows of the design, and the editors
/// with rows of their own (tables, lists and nested objects) take the whole width under their name.
/// </summary>
internal static class PropertyGridLayout
{
    private static bool _registered;

    public static void Register()
    {
        if (_registered)
        {
            return;
        }

        _registered = true;
        Control.LoadedEvent.AddClassHandler<Control>(Place);
    }

    private static void Place(Control cell, RoutedEventArgs e)
    {
        // The library gives its text boxes a font of their own; without it they take the theme's.
        if (cell is TextBox box && box.FindAncestorOfType<PropertyGridControl>() is not null)
        {
            box.ClearValue(TextBox.FontFamilyProperty);
        }

        // A cell is a direct child of the grid of a category, or of the root grid without categories.
        if (cell is Expander
            || cell.Parent is not Grid { ColumnDefinitions.Count: > 1 } grid
            || (grid.Parent is not Expander && grid.Name != "PropertiesGrid")
            || grid.FindAncestorOfType<PropertyGridControl>() is null)
        {
            return;
        }

        var wide = cell is TableEditor or ListEdit or Border { Child: PropertyGridControl };
        if (!wide)
        {
            // The name keeps to the edge of the row, level with the category header.
            cell.Margin = Grid.GetColumn(cell) == 0 ? new Thickness(0, 1, 4, 1) : new Thickness(4, 1);
            return;
        }

        var row = cell.TryFindResource("NoxRowHeight", out var found) && found is double height ? height : 24;
        var name = grid.Children.FirstOrDefault(c => c != cell && Grid.GetRow(c) == Grid.GetRow(cell) && Grid.GetColumn(c) == 0);
        if (name is not null)
        {
            name.VerticalAlignment = VerticalAlignment.Top;
            name.Margin = new Thickness(0, (row - name.DesiredSize.Height) / 2, 4, 0);
        }

        Grid.SetColumn(cell, 0);
        Grid.SetColumnSpan(cell, grid.ColumnDefinitions.Count);
        cell.Margin = new Thickness(0, row, 0, 4);
        if (cell is Border border)
        {
            border.CornerRadius = default;
            border.BorderThickness = new Thickness(1);
            border[!Border.BorderBrushProperty] = border.GetResourceObservable("NoxBorderSubtleBrush").ToBinding();
        }
    }
}
