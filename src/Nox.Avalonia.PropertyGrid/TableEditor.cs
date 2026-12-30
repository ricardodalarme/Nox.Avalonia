using System.Collections;
using System.ComponentModel;
using System.Globalization;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace Nox.Avalonia.PropertyGrid;

/// <summary>
/// An editable table over a list of objects. A cell is edited after Enter, a double click or typing; until
/// then Up and Down move between rows and Delete removes the row.
/// </summary>
public class TableEditor : ContentControl
{
    private readonly Type _element;
    private readonly TableEditorAttribute _options;
    private readonly PropertyDescriptor[] _columns;
    private readonly StackPanel _panel = new();

    public TableEditor(Type element, TableEditorAttribute options)
    {
        _element = element;
        _options = options;
        _columns = [.. TypeDescriptor.GetProperties(element).Cast<PropertyDescriptor>().Where(static p => !p.IsReadOnly && p.IsBrowsable)];
        Content = _panel;
    }

    /// <summary>Raised after a cell changed or a row was added or removed.</summary>
    public event Action? Edited;

    public IList? Rows
    {
        get;
        set
        {
            field = value;
            Build();
        }
    }

    protected override Type StyleKeyOverride => typeof(TableEditor);

    private void Build()
    {
        _panel.Children.Clear();
        var header = NewRow();
        header.Classes.Add("header");
        for (var i = 0; i < _columns.Length; i++)
        {
            Add(header, new TextBlock { Text = _columns[i].DisplayName, Classes = { "caption" } }, i);
        }

        _panel.Children.Add(header);
        foreach (var item in Rows?.Cast<object>() ?? [])
        {
            var row = NewRow();
            for (var i = 0; i < _columns.Length; i++)
            {
                Add(row, Cell(item, _columns[i]), i);
            }

            var remove = new Button
            {
                Classes = { "icon" },
                Content = new Icon { [!Icon.DataProperty] = this.GetResourceObservable("NoxIconClose").ToBinding() },
            };
            AutomationProperties.SetName(remove, _options.RemoveText);
            remove.Click += (_, _) => Remove(item);
            Add(row, remove, _columns.Length);
            row.Tag = item;
            _panel.Children.Add(row);
        }

        if (_element.GetConstructor(Type.EmptyTypes) is not null)
        {
            var add = new Button { Classes = { "quiet" }, Content = _options.AddText };
            add.Click += (_, _) =>
            {
                if (Rows is { } rows)
                {
                    rows.Add(Activator.CreateInstance(_element));
                    Build();
                    Edited?.Invoke();
                }
            };
            _panel.Children.Add(add);
        }
    }

    private Grid NewRow()
    {
        var row = new Grid { Classes = { "row" } };
        foreach (var column in _columns)
        {
            // Proportions, so the rows line up: text gets the most room.
            var share = column.PropertyType == typeof(string) ? 4.5 : column.PropertyType.IsEnum ? 4 : 2.5;
            row.ColumnDefinitions.Add(new ColumnDefinition(share, GridUnitType.Star));
        }

        row.ColumnDefinitions.Add(new ColumnDefinition { [!ColumnDefinition.WidthProperty] = this.GetResourceObservable("NoxTableActionWidth").ToBinding() });
        return row;
    }

    private static void Add(Grid row, Control cell, int column)
    {
        Grid.SetColumn(cell, column);
        row.Children.Add(cell);
    }

    private void Remove(object item)
    {
        if (Rows is { } rows)
        {
            rows.Remove(item);
            Build();
            Edited?.Invoke();
        }
    }

    private Control Cell(object item, PropertyDescriptor column)
    {
        var value = column.GetValue(item);
        var type = Nullable.GetUnderlyingType(column.PropertyType) ?? column.PropertyType;
        Control cell;
        if (type == typeof(bool))
        {
            var box = new CheckBox { IsChecked = value as bool?, HorizontalAlignment = HorizontalAlignment.Left };
            box.IsCheckedChanged += (_, _) => Write(box, item, column, box.IsChecked == true);
            cell = box;
        }
        else if (type.IsEnum)
        {
            var combo = new ComboBox { ItemsSource = Enum.GetValues(type), SelectedItem = value, HorizontalAlignment = HorizontalAlignment.Stretch };
            combo.SelectionChanged += (_, _) => Write(combo, item, column, combo.SelectedItem);
            cell = combo;
        }
        else
        {
            cell = TextCell(item, column, type);
        }

        cell.Classes.Add("cell");
        AutomationProperties.SetName(cell, column.DisplayName);
        return cell;
    }

    private TextBox TextCell(object item, PropertyDescriptor column, Type type)
    {
        string Current() => Convert.ToString(column.GetValue(item), CultureInfo.CurrentCulture) ?? string.Empty;
        var box = new TextBox { Text = Current(), IsReadOnly = true };

        void Commit()
        {
            if (box.IsReadOnly || box.Text == Current())
            {
                box.IsReadOnly = true;
                return;
            }

            try
            {
                Write(box, item, column, Convert.ChangeType(box.Text, type, CultureInfo.CurrentCulture));
                box.IsReadOnly = true;
            }
            catch (Exception e) when (e is FormatException or OverflowException or InvalidCastException)
            {
                // The text stays, flagged: it is never silently replaced.
                DataValidationErrors.SetErrors(box, [e.Message]);
            }
        }

        box.DoubleTapped += (_, _) => box.IsReadOnly = false;
        box.LostFocus += (_, _) => Commit();
        box.AddHandler(TextInputEvent, (_, e) =>
        {
            if (box.IsReadOnly)
            {
                box.IsReadOnly = false;
                box.Text = e.Text;
                box.CaretIndex = box.Text?.Length ?? 0;
                e.Handled = true;
            }
        }, RoutingStrategies.Tunnel);
        box.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                if (box.IsReadOnly)
                {
                    box.IsReadOnly = false;
                    box.SelectAll();
                }
                else
                {
                    Commit();
                }
            }
            else if (e.Key == Key.Escape && !box.IsReadOnly)
            {
                box.Text = Current();
                DataValidationErrors.ClearErrors(box);
                box.IsReadOnly = true;
            }
            else if (box.IsReadOnly && e.Key == Key.Delete)
            {
                Remove(item);
            }
            else if (box.IsReadOnly && e.Key is Key.Up or Key.Down)
            {
                Move(box, e.Key == Key.Down ? 1 : -1);
            }
            else
            {
                return;
            }

            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        return box;
    }

    private void Move(Control cell, int step)
    {
        if (cell.GetVisualParent() is not Grid row)
        {
            return;
        }

        var index = _panel.Children.IndexOf(row) + step;
        if (index > 0 && index < _panel.Children.Count && _panel.Children[index] is Grid next)
        {
            next.Children.FirstOrDefault(c => Grid.GetColumn(c) == Grid.GetColumn(cell))?.Focus(NavigationMethod.Directional);
        }
    }

    private void Write(Control cell, object item, PropertyDescriptor column, object? value)
    {
        if (Equals(column.GetValue(item), value))
        {
            return;
        }

        try
        {
            column.SetValue(item, value);
            DataValidationErrors.ClearErrors(cell);
            Edited?.Invoke();
        }
        catch (Exception e)
        {
            // A setter that rejects a value says so by throwing.
            DataValidationErrors.SetErrors(cell, [e.InnerException?.Message ?? e.Message]);
        }
    }
}
