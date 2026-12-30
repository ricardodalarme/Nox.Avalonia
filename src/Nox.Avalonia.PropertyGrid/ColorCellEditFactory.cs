using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.PropertyGrid.Controls;
using Avalonia.PropertyGrid.Controls.Factories;
using Nox.Avalonia.ColorPicker;

namespace Nox.Avalonia.PropertyGrid;

internal sealed class ColorCellEditFactory : AbstractCellEditFactory
{
    // Before the built-in color and string editors.
    public override int ImportPriority => base.ImportPriority + 100000;

    public override Control? HandleNewProperty(PropertyCellContext context)
    {
        var type = context.Property.PropertyType;
        var options = context.Property.Attributes.OfType<ColorEditorAttribute>().FirstOrDefault();
        var isText = type == typeof(string);
        if (!(isText ? options is not null : type == typeof(Color) || type == typeof(Color?)))
        {
            return null;
        }

        var field = new ColorField { IsAlphaEnabled = !isText || options!.Alpha };
        field.PropertyChanged += (_, e) =>
        {
            if (isText && e.Property == ColorField.TextProperty)
            {
                if ((field.Text ?? string.Empty) != (context.GetValue() as string ?? string.Empty))
                {
                    SetAndRaise(context, field, field.Text);
                }
            }
            else if (!isText && e.Property == ColorField.ColorProperty)
            {
                // A color that cannot be none keeps the one it had.
                if (field.Color is null && type == typeof(Color))
                {
                    field.Color = (Color?)context.GetValue();
                }
                else if (field.Color != (Color?)context.GetValue())
                {
                    SetAndRaise(context, field, field.Color);
                }
            }
        };
        return field;
    }

    public override bool HandlePropertyChanged(PropertyCellContext context)
    {
        if (context.CellEdit is not ColorField field)
        {
            return false;
        }

        var value = context.GetValue();
        if (context.Property.PropertyType == typeof(string))
        {
            field.Text = (string?)value;
        }
        else
        {
            field.Color = (Color?)value;
        }

        ValidateProperty(field, context.Property, context.Target);
        return true;
    }

    public override void HandleReadOnlyStateChanged(Control control, bool readOnly) => control.IsEnabled = !readOnly;
}
