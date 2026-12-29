using Avalonia;
using Avalonia.Headless;

namespace Nox.Avalonia.Demo;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // --screenshots <folder> renders every page in both themes without a display.
        if (args is ["--screenshots", var folder])
        {
            Screenshots.Take(folder);
            return 0;
        }

        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();
}
