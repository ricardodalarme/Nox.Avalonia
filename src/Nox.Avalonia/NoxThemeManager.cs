using Avalonia.Styling;

namespace Nox.Avalonia;

public enum NoxThemeMode
{
    Dark,
    Light,
    System,
}

/// <summary>Switches the theme variant at run time.</summary>
public class NoxThemeManager
{
    public static NoxThemeManager Instance { get; } = new();

    public NoxThemeMode CurrentMode { get; private set; } = NoxThemeMode.Dark;

    public event EventHandler<NoxThemeMode>? ThemeModeChanged;

    public void SetTheme(NoxThemeMode mode)
    {
        CurrentMode = mode;
        Application.Current?.RequestedThemeVariant = mode switch
        {
            NoxThemeMode.Light => ThemeVariant.Light,
            NoxThemeMode.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
        ThemeModeChanged?.Invoke(this, mode);
    }

    /// <summary>Goes to the other variant than the one shown.</summary>
    public void ToggleTheme() =>
        SetTheme(Application.Current?.ActualThemeVariant == ThemeVariant.Light ? NoxThemeMode.Dark : NoxThemeMode.Light);
}
