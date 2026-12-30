using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace Nox.Avalonia.ColorPicker;

/// <summary>The Nox look of the color controls. Add it after <see cref="NoxTheme"/>.</summary>
public class NoxColorPickerTheme : Styles
{
    public NoxColorPickerTheme(IServiceProvider? sp = null) => AvaloniaXamlLoader.Load(sp, this);
}
