using Avalonia.Controls;
using Avalonia.Input;

namespace Nox.Avalonia;

/// <summary>A wrap panel whose arrow keys move in two dimensions.</summary>
public class AssetPanel : WrapPanel, INavigableContainer
{
    IInputElement? INavigableContainer.GetControl(NavigationDirection direction, IInputElement? from, bool wrap)
    {
        var index = from is Control control ? Children.IndexOf(control) : -1;
        if (Children.Count == 0)
        {
            return null;
        }

        var target = direction switch
        {
            NavigationDirection.First => 0,
            NavigationDirection.Last => Children.Count - 1,
            NavigationDirection.Next or NavigationDirection.Right => index + 1,
            NavigationDirection.Previous or NavigationDirection.Left => index - 1,
            NavigationDirection.Up => Vertical(index, -1),
            NavigationDirection.Down => Vertical(index, 1),
            _ => index,
        };
        return target >= 0 && target < Children.Count ? Children[target] : from;
    }

    // The closest child of the row above or below.
    private int Vertical(int index, int step)
    {
        if (index < 0)
        {
            return 0;
        }

        var origin = Children[index].Bounds.Center;
        var best = index;
        var bestRow = double.MaxValue;
        var bestColumn = double.MaxValue;
        for (var i = 0; i < Children.Count; i++)
        {
            var center = Children[i].Bounds.Center;
            var row = (center.Y - origin.Y) * step;
            var column = Math.Abs(center.X - origin.X);
            if (row > 1 && (row < bestRow - 1 || (row <= bestRow + 1 && column < bestColumn)))
            {
                (best, bestRow, bestColumn) = (i, row, column);
            }
        }

        return best;
    }
}
