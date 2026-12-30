using Avalonia.Controls;
using Avalonia.Media;

namespace Nox.Avalonia.Demo.Pages;

public partial class Inputs : UserControl
{
    public Inputs()
    {
        InitializeComponent();
        Tint.Swatches = [.. new[] { "#D9A83C", "#6CB56C", "#5B9DD9", "#E5645A", "#A6A6A6" }.Select(Color.Parse)];
    }
}
