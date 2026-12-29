using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;

namespace Nox.Avalonia.Demo;

internal static class Screenshots
{
    public static void Take(string folder)
    {
        Directory.CreateDirectory(folder);
        AppBuilder.Configure<App>()
            .UseSkia()
            .UseHarfBuzz()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .SetupWithoutStarting();

        foreach (var variant in new[] { ThemeVariant.Dark, ThemeVariant.Light })
        {
            Application.Current!.RequestedThemeVariant = variant;
            var window = new MainWindow { Width = 1280, Height = 960 };
            window.Show();
            for (var page = 0; page < window.Pages.ItemCount; page++)
            {
                window.Pages.SelectedIndex = page;
                Settle();
                var name = (string)((TabItem)window.Pages.Items[page]!).Header!;
                using var frame = window.CaptureRenderedFrame();
                frame?.Save(Path.Combine(folder, $"{variant.Key.ToString()!.ToLowerInvariant()}-{page}-{name.Replace(' ', '-')}.png"), new PngBitmapEncoderOptions());
            }

            window.Close();
        }
    }

    private static void Settle()
    {
        for (var i = 0; i < 4; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }
}
