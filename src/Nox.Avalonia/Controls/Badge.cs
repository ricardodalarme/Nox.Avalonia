using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;

namespace Nox.Avalonia;

public enum BadgeKind
{
    Count,
    Error,
    Warning,
    Success,
    Unsaved,
}

/// <summary>A small fact attached to another element.</summary>
[PseudoClasses(":count", ":error", ":warning", ":success", ":unsaved")]
public partial class Badge : TemplatedControl
{
    [GeneratedStyledProperty]
    public partial BadgeKind Kind { get; set; }

    [GeneratedStyledProperty]
    public partial object? Value { get; set; }

    public Badge() => Update();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == KindProperty)
        {
            Update();
        }
    }

    private void Update()
    {
        PseudoClasses.Set(":count", Kind == BadgeKind.Count);
        PseudoClasses.Set(":error", Kind == BadgeKind.Error);
        PseudoClasses.Set(":warning", Kind == BadgeKind.Warning);
        PseudoClasses.Set(":success", Kind == BadgeKind.Success);
        PseudoClasses.Set(":unsaved", Kind == BadgeKind.Unsaved);
    }
}
