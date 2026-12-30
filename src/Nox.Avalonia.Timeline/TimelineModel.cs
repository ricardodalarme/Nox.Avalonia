namespace Nox.Avalonia.Timeline;

/// <summary>The color family of a clip.</summary>
public enum TimelineTone
{
    Neutral,
    Accent,
    Success,
    Warning,
    Error,
}

/// <summary>
/// Between which values a clip may be changed. A start that cannot vary makes it unmovable, a length that
/// cannot vary makes it unresizable.
/// </summary>
public sealed record TimelineLimits(TimeSpan MinStart, TimeSpan MaxStart, TimeSpan MinLength, TimeSpan MaxLength)
{
    /// <summary>Anywhere, at any length.</summary>
    public static TimelineLimits Free { get; } = new(TimeSpan.Zero, TimeSpan.MaxValue, TimeSpan.Zero, TimeSpan.MaxValue);
}

/// <summary>One thing that happens on a track.</summary>
/// <param name="Id">Unique on its timeline: the selection and the keyboard stay with it when the tracks are rebuilt.</param>
/// <param name="Label">The words on it.</param>
/// <param name="Start">When it starts.</param>
/// <param name="Length">How long it lasts; zero for an instant.</param>
public sealed record TimelineClip(string Id, string Label, TimeSpan Start, TimeSpan Length)
{
    public TimelineTone Tone { get; init; }

    /// <summary>What can be changed; <see langword="null"/> for a fixed clip.</summary>
    public TimelineLimits? Limits { get; init; }

    /// <summary>Whether it may be dragged to another track.</summary>
    public bool CanChangeTrack { get; init; }

    public bool IsEnabled { get; init; } = true;

    /// <summary>The accessible name; without it, the label, track and times.</summary>
    public string? Name { get; init; }

    /// <summary>Anything the app wants back with the clip.</summary>
    public object? Tag { get; init; }

    public TimeSpan End => Start + Length;

    public bool CanMove => Limits is { } limits && limits.MaxStart > limits.MinStart;

    public bool CanResize => Limits is { } limits && limits.MaxLength > limits.MinLength;
}

/// <summary>A named row of clips.</summary>
public sealed record TimelineTrack(string Id, string Name, IReadOnlyList<TimelineClip> Clips)
{
    /// <summary>Anything the app wants back with the track.</summary>
    public object? Tag { get; init; }
}

/// <summary>
/// A change the user made to a clip, in one piece: a move, a resize from either end, another track, or
/// several of these. The app applies it as one undo step.
/// </summary>
public sealed record TimelineChange(TimelineClip Clip, TimelineTrack Track, TimeSpan Start, TimeSpan Length);
