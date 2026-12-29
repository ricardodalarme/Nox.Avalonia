using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace Nox.Avalonia;

/// <summary>The head of a workspace: thumbnail, title, caption and actions.</summary>
public partial class PageHeader : TemplatedControl
{
    [GeneratedStyledProperty]
    public partial string? Title { get; set; }

    [GeneratedStyledProperty]
    public partial string? Caption { get; set; }

    [GeneratedStyledProperty]
    public partial IImage? Thumbnail { get; set; }

    public AvaloniaList<Control> Actions { get; } = [];
}
