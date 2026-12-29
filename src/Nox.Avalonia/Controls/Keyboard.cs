using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace Nox.Avalonia;

/// <summary>The keyboard behavior of the design that Avalonia does not have by itself.</summary>
internal static class Keyboard
{
    private static bool _registered;

    public static void Register()
    {
        if (_registered)
        {
            return;
        }

        _registered = true;
        InputElement.KeyDownEvent.AddClassHandler<TabControl>(CycleTabs);
        InputElement.KeyDownEvent.AddClassHandler<TopLevel>(CycleRegions);

        // A tooltip also shows on keyboard focus.
        InputElement.GotFocusEvent.AddClassHandler<Control>((control, e) =>
        {
            if (ReferenceEquals(e.Source, control) && e.NavigationMethod == NavigationMethod.Tab && ToolTip.GetTip(control) is not null)
            {
                ToolTip.SetIsOpen(control, true);
            }
        });
        InputElement.LostFocusEvent.AddClassHandler<Control>((control, e) =>
        {
            if (ReferenceEquals(e.Source, control) && ToolTip.GetIsOpen(control))
            {
                ToolTip.SetIsOpen(control, false);
            }
        });
    }

    private static void CycleTabs(TabControl tabs, KeyEventArgs e)
    {
        if (e.Key != Key.Tab || !e.KeyModifiers.HasFlag(KeyModifiers.Control) || tabs.ItemCount == 0)
        {
            return;
        }

        var step = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? tabs.ItemCount - 1 : 1;
        tabs.SelectedIndex = (tabs.SelectedIndex + step) % tabs.ItemCount;
        tabs.ContainerFromIndex(tabs.SelectedIndex)?.Focus(NavigationMethod.Tab);
        e.Handled = true;
    }

    private static void CycleRegions(TopLevel top, KeyEventArgs e)
    {
        if (e.Key != Key.F6)
        {
            return;
        }

        var regions = top.GetVisualDescendants()
            .OfType<Control>()
            .Where(static c => c is Pane or Toolbar or StatusBar or TabControl && c.IsEffectivelyVisible && FirstFocusable(c) is not null)
            .ToList();
        if (regions.Count == 0)
        {
            return;
        }

        var focused = top.FocusManager?.GetFocusedElement() as Visual;
        var current = regions.FindLastIndex(r => focused is not null && (r == focused || r.IsVisualAncestorOf(focused)));
        var step = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? -1 : 1;
        var next = current < 0 ? 0 : (current + step + regions.Count) % regions.Count;
        FirstFocusable(regions[next])?.Focus(NavigationMethod.Tab);
        e.Handled = true;
    }

    private static InputElement? FirstFocusable(Visual region) =>
        region.GetVisualDescendants().OfType<InputElement>()
            .FirstOrDefault(static c => c is { Focusable: true, IsEffectivelyVisible: true, IsEffectivelyEnabled: true } and not ScrollViewer);
}
