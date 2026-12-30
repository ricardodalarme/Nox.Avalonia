using System.Collections;
using System.Windows.Input;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Metadata;
using Avalonia.Threading;

namespace Nox.Avalonia;

/// <summary>
/// A long list to pick from, under group headings and with a search box: the content of the flyout of an
/// "Add" button. A pick runs <see cref="Command"/> with the item and closes the flyout.
/// </summary>
[TemplatePart("PART_Search", typeof(TextBox))]
[TemplatePart("PART_Items", typeof(Panel))]
public partial class SearchMenu : TemplatedControl
{
    [GeneratedStyledProperty]
    public partial IEnumerable? ItemsSource { get; set; }

    /// <summary>What an item says, and what the search matches; the item's text without it.</summary>
    [AssignBinding]
    [InheritDataTypeFromItems(nameof(ItemsSource))]
    public BindingBase? TextSelector { get; set; }

    /// <summary>What names the group of an item. Groups come in the order their first item does.</summary>
    [AssignBinding]
    [InheritDataTypeFromItems(nameof(ItemsSource))]
    public BindingBase? GroupSelector { get; set; }

    [GeneratedStyledProperty]
    public partial ICommand? Command { get; set; }

    [GeneratedStyledProperty]
    public partial string? SearchHint { get; set; }

    [GeneratedStyledProperty]
    public partial string? NoMatchesText { get; set; }

    private TextBox? _search;
    private Panel? _items;
    private TextBlock? _empty;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _search?.TextChanged -= OnSearch;
        _search = e.NameScope.Find<TextBox>("PART_Search");
        _items = e.NameScope.Find<Panel>("PART_Items");
        _empty = e.NameScope.Find<TextBlock>("PART_Empty");
        _search?.TextChanged += OnSearch;
        Rebuild();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        // Each opening starts over.
        Dispatcher.UIThread.Post(() =>
        {
            _search?.Text = string.Empty;
            _search?.Focus();
        }, DispatcherPriority.Loaded);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemsSourceProperty)
        {
            Rebuild();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || _items is null)
        {
            return;
        }

        var buttons = _items.Children.OfType<Button>().ToList();
        var at = buttons.FindIndex(button => ReferenceEquals(button, e.Source));
        if (e.Key is Key.Down && buttons.Count > 0)
        {
            buttons[Math.Min(at + 1, buttons.Count - 1)].Focus(NavigationMethod.Directional);
        }
        else if (e.Key is Key.Up && at >= 0)
        {
            (at == 0 ? (Control?)_search : buttons[at - 1])?.Focus(NavigationMethod.Directional);
        }
        else if (e.Key is Key.Enter && ReferenceEquals(e.Source, _search) && buttons.Count > 0)
        {
            Pick(buttons[0].Tag);
        }
        else
        {
            return;
        }

        e.Handled = true;
    }

    private void OnSearch(object? sender, TextChangedEventArgs e) => Rebuild();

    private void Pick(object? item)
    {
        // Read before closing, which takes the data context, and so a bound command, away.
        var command = Command;
        this.FindLogicalAncestorOfType<Popup>()?.Close();
        if (command?.CanExecute(item) == true)
        {
            command.Execute(item);
        }
    }

    private void Rebuild()
    {
        if (_items is null)
        {
            return;
        }

        var filter = _search?.Text?.Trim() ?? string.Empty;
        var groups = (ItemsSource?.Cast<object>() ?? [])
            .Select(item => (Item: item, Text: GroupedList.Read(TextSelector, item)))
            .Where(entry => entry.Text.Contains(filter, StringComparison.CurrentCultureIgnoreCase))
            .GroupBy(entry => GroupSelector is null ? string.Empty : GroupedList.Read(GroupSelector, entry.Item));

        _items.Children.Clear();
        foreach (var group in groups)
        {
            if (group.Key.Length > 0)
            {
                _items.Children.Add(new TextBlock { Text = group.Key, Classes = { "caption", "group" } });
            }

            foreach (var (item, text) in group)
            {
                var button = new Button { Content = text, Tag = item, Classes = { "quiet", "row" } };
                AutomationProperties.SetName(button, text);
                button.Click += (_, _) => Pick(item);
                _items.Children.Add(button);
            }
        }

        _empty?.IsVisible = _items.Children.Count == 0;
    }
}
