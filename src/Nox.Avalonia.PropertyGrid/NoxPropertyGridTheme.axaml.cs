using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.PropertyGrid.Services;
using Avalonia.Styling;
using PropertyGridControl = Avalonia.PropertyGrid.Controls.PropertyGrid;

namespace Nox.Avalonia.PropertyGrid;

/// <summary>The Nox look of the property grid. Add it after <see cref="NoxTheme"/>.</summary>
public class NoxPropertyGridTheme : Styles
{
    static NoxPropertyGridTheme()
    {
        CellEditFactoryService.Default.AddFactory(new TableCellEditFactory());
        CellEditFactoryService.Default.AddFactory(new ColorCellEditFactory());
        PropertyGridLayout.Register();

        // The grid declares styles of its own, which win over the application's. Ours go after them.
        Control.LoadedEvent.AddClassHandler<PropertyGridControl>(static (grid, _) =>
        {
            if (!grid.Styles.OfType<PropertyGridStyles>().Any())
            {
                grid.Styles.Add(new PropertyGridStyles());
                PropertyGridBehaviors.Attach(grid);
            }
        });
    }

    public NoxPropertyGridTheme(IServiceProvider? sp = null) => AvaloniaXamlLoader.Load(sp, this);
}
