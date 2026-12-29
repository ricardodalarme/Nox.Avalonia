using System.Collections;
using Avalonia.Controls;
using Avalonia.PropertyGrid.Controls;
using Avalonia.PropertyGrid.Controls.Factories;

namespace Nox.Avalonia.PropertyGrid;

internal sealed class TableCellEditFactory : AbstractCellEditFactory
{
    // Before the built-in collection editor.
    public override int ImportPriority => base.ImportPriority + 100000;

    public override Control? HandleNewProperty(PropertyCellContext context)
    {
        if (context.Property.Attributes.OfType<TableEditorAttribute>().FirstOrDefault() is not { } options
            || ElementType(context.Property.PropertyType) is not { } element)
        {
            return null;
        }

        var editor = new TableEditor(element, options);
        editor.Edited += () => HandleRaiseEvent(context, editor);
        return editor;
    }

    public override bool HandlePropertyChanged(PropertyCellContext context)
    {
        if (context.CellEdit is not TableEditor editor)
        {
            return false;
        }

        editor.Rows = context.Property.GetValue(context.Target) as IList;
        return true;
    }

    public override void HandleReadOnlyStateChanged(Control control, bool readOnly) => control.IsEnabled = !readOnly;

    private static Type? ElementType(Type list) =>
        typeof(IList).IsAssignableFrom(list)
            ? list.GetInterfaces().Append(list)
                .FirstOrDefault(static i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IList<>))
                ?.GetGenericArguments()[0]
            : null;
}
