using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;

namespace Nox.Avalonia;

/// <summary>A named region of a workspace: a header with actions above its content.</summary>
[PseudoClasses(":collapsible", ":collapsed")]
public partial class Pane : HeaderedContentControl
{
    /// <summary>Whether the header collapses the content.</summary>
    [GeneratedStyledProperty]
    public partial bool IsCollapsible { get; set; }

    [GeneratedStyledProperty(DefaultValue = true, DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsExpanded { get; set; }

    /// <summary>The controls at the right of the header.</summary>
    public AvaloniaList<Control> Actions { get; } = [];

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsCollapsibleProperty || change.Property == IsExpandedProperty)
        {
            PseudoClasses.Set(":collapsible", IsCollapsible);
            PseudoClasses.Set(":collapsed", IsCollapsible && !IsExpanded);
        }
    }
}
