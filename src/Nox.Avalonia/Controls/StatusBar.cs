using Avalonia.Controls;

namespace Nox.Avalonia;

/// <summary>A message at the left, and counts or quiet buttons (the items) at the right.</summary>
public partial class StatusBar : ItemsControl
{
    [GeneratedStyledProperty]
    public partial string? Message { get; set; }
}
