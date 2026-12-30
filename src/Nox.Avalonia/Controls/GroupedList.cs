using System.Collections;
using System.Collections.Specialized;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Metadata;

namespace Nox.Avalonia;

/// <summary>The header row of a group of a <see cref="GroupedList"/>.</summary>
public sealed record GroupedListHeader(string Name, int Count, bool IsExpanded);

/// <summary>An item row of a <see cref="GroupedList"/>.</summary>
public sealed record GroupedListRow(object Item);

/// <summary>A list under collapsible headers with a search box.</summary>
[TemplatePart("PART_Search", typeof(TextBox))]
[TemplatePart("PART_List", typeof(ListBox))]
public partial class GroupedList : TemplatedControl
{
    [GeneratedStyledProperty]
    public partial IEnumerable? ItemsSource { get; set; }

    /// <summary>What names the group of an item.</summary>
    [AssignBinding]
    [InheritDataTypeFromItems(nameof(ItemsSource))]
    public BindingBase? GroupSelector { get; set; }

    /// <summary>What the search matches; the item's text without it.</summary>
    [AssignBinding]
    [InheritDataTypeFromItems(nameof(ItemsSource))]
    public BindingBase? FilterSelector { get; set; }

    [GeneratedStyledProperty]
    public partial IDataTemplate? ItemTemplate { get; set; }

    [GeneratedStyledProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial object? SelectedItem { get; set; }

    [GeneratedStyledProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string? FilterText { get; set; }

    [GeneratedStyledProperty]
    public partial string? SearchHint { get; set; }

    [GeneratedStyledProperty]
    public partial string? NoMatchesText { get; set; }

    [GeneratedStyledProperty]
    public partial string? ClearFilterText { get; set; }

    /// <summary>The names of the collapsed groups. Keep it to keep the state.</summary>
    [GeneratedStyledProperty]
    public partial IList<string>? CollapsedGroups { get; set; }

    private readonly AvaloniaList<object> _rows = [];
    private TextBox? _search;
    private ListBox? _list;
    private EmptyState? _empty;
    private bool _syncing;

    public GroupedList() => CollapsedGroups = new List<string>();

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _search?.KeyDown -= OnSearchKey;
        if (_list is not null)
        {
            _list.SelectionChanged -= OnSelected;
            _list.RemoveHandler(KeyDownEvent, OnListKey);
            _list.Tapped -= OnTapped;
        }

        _search = e.NameScope.Find<TextBox>("PART_Search");
        _list = e.NameScope.Find<ListBox>("PART_List");
        _empty = e.NameScope.Find<EmptyState>("PART_Empty");
        _search?.KeyDown += OnSearchKey;
        if (_empty is not null)
        {
            _empty.Command = new Clear(this);
        }

        if (_list is not null)
        {
            _list.ItemsSource = _rows;
            _list.SelectionChanged += OnSelected;
            _list.AddHandler(KeyDownEvent, OnListKey, RoutingStrategies.Tunnel);
            _list.Tapped += OnTapped;
        }

        Rebuild();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemsSourceProperty)
        {
            if (change.OldValue is INotifyCollectionChanged old)
            {
                old.CollectionChanged -= OnItemsChanged;
            }

            if (change.NewValue is INotifyCollectionChanged now)
            {
                now.CollectionChanged += OnItemsChanged;
            }

            Rebuild();
        }
        else if (change.Property == FilterTextProperty || change.Property == CollapsedGroupsProperty)
        {
            Rebuild();
        }
        else if (change.Property == SelectedItemProperty)
        {
            Select();
        }
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();

    // Reads a selector on one item through a throwaway control, so compiled bindings work too.
    internal static string Read(BindingBase? selector, object item)
    {
        if (selector is null)
        {
            return item.ToString() ?? string.Empty;
        }

        var probe = new Control { DataContext = item };
        probe.Bind(TagProperty, selector);
        return probe.Tag?.ToString() ?? string.Empty;
    }

    private void Rebuild()
    {
        if (_list is null)
        {
            return;
        }

        var filter = FilterText?.Trim() ?? string.Empty;
        var groups = (ItemsSource?.Cast<object>() ?? [])
            .Where(item => filter.Length == 0 || Read(FilterSelector, item).Contains(filter, StringComparison.CurrentCultureIgnoreCase))
            .GroupBy(item => GroupSelector is null ? string.Empty : Read(GroupSelector, item));
        var rows = new List<object>();
        foreach (var group in groups)
        {
            // A search opens every group that has a match.
            var open = filter.Length > 0 || CollapsedGroups?.Contains(group.Key) != true;
            rows.Add(new GroupedListHeader(group.Key, group.Count(), open));
            if (open)
            {
                rows.AddRange(group.Select(static item => new GroupedListRow(item)));
            }
        }

        _syncing = true;
        _rows.Clear();
        _rows.AddRange(rows);
        _syncing = false;
        _empty?.IsVisible = rows.Count == 0 && filter.Length > 0;
        Select();
    }

    private void Select()
    {
        if (_list is null || _syncing)
        {
            return;
        }

        _syncing = true;
        _list.SelectedItem = _rows.OfType<GroupedListRow>().FirstOrDefault(r => Equals(r.Item, SelectedItem));
        _syncing = false;
    }

    private void OnSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (!_syncing && _list?.SelectedItem is GroupedListRow row)
        {
            _syncing = true;
            SetCurrentValue(SelectedItemProperty, row.Item);
            _syncing = false;
        }
    }

    private void Toggle(GroupedListHeader header, bool expand)
    {
        if (header.IsExpanded == expand || CollapsedGroups is not { } collapsed)
        {
            return;
        }

        if (expand)
        {
            collapsed.Remove(header.Name);
        }
        else
        {
            collapsed.Add(header.Name);
        }

        Rebuild();
        var index = _rows.ToList().FindIndex(r => r is GroupedListHeader h && h.Name == header.Name);
        if (index >= 0)
        {
            _list!.SelectedIndex = index;
            _list.ContainerFromIndex(index)?.Focus(NavigationMethod.Directional);
        }
    }

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is StyledElement { DataContext: GroupedListHeader header })
        {
            Toggle(header, !header.IsExpanded);
        }
    }

    private void OnListKey(object? sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Left or Key.Right) || _list?.SelectedItem is not GroupedListHeader header)
        {
            return;
        }

        Toggle(header, e.Key == Key.Right);
        e.Handled = true;
    }

    private void OnSearchKey(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Down || _list is null || _rows.Count == 0)
        {
            return;
        }

        _list.SelectedIndex = Math.Max(0, _list.SelectedIndex);
        _list.ContainerFromIndex(_list.SelectedIndex)?.Focus(NavigationMethod.Directional);
        e.Handled = true;
    }

    private sealed class Clear(GroupedList list) : System.Windows.Input.ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => list.FilterText = null;
    }
}
