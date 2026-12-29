using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace Nox.Avalonia;

/// <summary>The Nox theme. Add it to the application styles.</summary>
public class NoxTheme : Styles
{
    public NoxTheme(IServiceProvider? sp = null)
    {
        AvaloniaXamlLoader.Load(sp, this);
        Keyboard.Register();
    }
}
