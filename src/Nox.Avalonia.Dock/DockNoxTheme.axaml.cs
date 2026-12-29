using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace Nox.Avalonia.Dock;

/// <summary>The Nox colors on the Simple theme of Dock. Add it after <see cref="NoxTheme"/>.</summary>
public class DockNoxTheme : Styles
{
    public DockNoxTheme(IServiceProvider? sp = null) => AvaloniaXamlLoader.Load(sp, this);
}
