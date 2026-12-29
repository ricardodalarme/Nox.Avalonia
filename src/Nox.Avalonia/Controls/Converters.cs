using Avalonia.Data.Converters;

namespace Nox.Avalonia;

/// <summary>Converters the Nox templates use.</summary>
public static class Converters
{
    /// <summary>A validation error as text: exceptions show their message.</summary>
    public static IValueConverter ErrorMessage { get; } =
        new FuncValueConverter<object?, string?>(static error => error is Exception e ? e.Message : error?.ToString());

    /// <summary>The indent of a tree row of a given level.</summary>
    public static IValueConverter TreeIndent { get; } = new FuncValueConverter<int, Thickness>(static level =>
        new Thickness(level * (Application.Current?.TryGetResource("NoxTreeIndent", null, out var v) == true && v is double d ? d : 16), 0, 0, 0));
}
