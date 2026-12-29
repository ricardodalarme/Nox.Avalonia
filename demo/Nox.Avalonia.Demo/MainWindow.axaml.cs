using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Nox.Avalonia.Demo;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        DataContext = new Sample();
        InitializeComponent();
    }

    private void OnToggleTheme(object? sender, RoutedEventArgs e) => NoxThemeManager.Instance.ToggleTheme();
}
