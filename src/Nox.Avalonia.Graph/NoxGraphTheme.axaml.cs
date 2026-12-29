using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace Nox.Avalonia.Graph;

/// <summary>The Nox look of <see cref="GraphView"/>. Add it after <see cref="NoxTheme"/>.</summary>
public class NoxGraphTheme : Styles
{
    public NoxGraphTheme(IServiceProvider? sp = null) => AvaloniaXamlLoader.Load(sp, this);
}
