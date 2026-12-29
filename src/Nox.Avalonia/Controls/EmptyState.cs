using System.Windows.Input;
using Avalonia.Controls.Primitives;

namespace Nox.Avalonia;

/// <summary>One line saying why there is nothing, and at most one action.</summary>
public partial class EmptyState : TemplatedControl
{
    [GeneratedStyledProperty]
    public partial string? Message { get; set; }

    [GeneratedStyledProperty]
    public partial string? ActionText { get; set; }

    [GeneratedStyledProperty]
    public partial ICommand? Command { get; set; }

    [GeneratedStyledProperty]
    public partial object? CommandParameter { get; set; }
}
