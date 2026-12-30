using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;

namespace Nox.Avalonia.Timeline;

/// <summary>A clip as drawn: a block as long as it lasts, with its label on it or, when too short, beside it.</summary>
[PseudoClasses(":selected", ":fixed", ":outside", ":instant", ":movable", ":start-grip", ":end-grip", ":neutral", ":accent", ":success", ":warning", ":error")]
public partial class TimelineClipView : TemplatedControl
{
    [GeneratedStyledProperty]
    public partial string? Label { get; set; }

    /// <summary>The width of the block; the control is wider when the label stands beside it.</summary>
    [GeneratedStyledProperty]
    public partial double BlockWidth { get; set; }

    /// <summary>Keeps the label of a block in sight when the block starts before the view does.</summary>
    [GeneratedStyledProperty]
    public partial Thickness LabelMargin { get; set; }

    internal TimelineClip Item { get; private set; } = null!;

    internal TimelineTrack Track { get; private set; } = null!;

    public TimelineClipView() => Focusable = true;

    internal void Show(TimelineClip clip, TimelineTrack track, bool selected)
    {
        Item = clip;
        Track = track;
        Label = clip.Label;
        IsEnabled = clip.IsEnabled;
        PseudoClasses.Set(":selected", selected);
        PseudoClasses.Set(":fixed", !clip.CanMove && !clip.CanResize);
        PseudoClasses.Set(":movable", clip.CanMove);
        PseudoClasses.Set(":instant", clip.Length == TimeSpan.Zero);
        PseudoClasses.Set(":end-grip", clip.CanResize);
        PseudoClasses.Set(":start-grip", clip.CanResize && clip.CanMove);
        foreach (var tone in Enum.GetValues<TimelineTone>())
        {
            PseudoClasses.Set(":" + tone.ToString().ToLowerInvariant(), clip.Tone == tone);
        }
    }

    internal bool IsOutside
    {
        set => PseudoClasses.Set(":outside", value);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    private sealed class Peer(TimelineClipView owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

        protected override bool IsContentElementCore() => true;

        protected override bool IsControlElementCore() => true;
    }
}
