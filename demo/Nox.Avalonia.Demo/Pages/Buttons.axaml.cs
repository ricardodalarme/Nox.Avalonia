using Avalonia.Controls;
using Avalonia.Input;

namespace Nox.Avalonia.Demo.Pages;

public partial class Buttons : UserControl
{
    public Buttons()
    {
        InitializeComponent();
        Loaded += (_, _) => this.FindControl<Button>("Focused")?.Focus(NavigationMethod.Tab);
    }
}
