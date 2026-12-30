using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace Nox.Avalonia.Timeline;

/// <summary>The Nox look of the timeline. Add it after <see cref="NoxTheme"/>.</summary>
public class NoxTimelineTheme : Styles
{
    public NoxTimelineTheme(IServiceProvider? sp = null) => AvaloniaXamlLoader.Load(sp, this);
}
