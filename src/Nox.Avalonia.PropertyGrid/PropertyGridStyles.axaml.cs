using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace Nox.Avalonia.PropertyGrid;

internal partial class PropertyGridStyles : Styles
{
    public PropertyGridStyles() => AvaloniaXamlLoader.Load(this);
}
