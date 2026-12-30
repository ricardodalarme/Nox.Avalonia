using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Avalonia.Threading;
using Nox.Avalonia.Timeline;

namespace Nox.Avalonia.Demo;

/// <summary>A small cutscene, to show the timeline editing and playing without code-behind.</summary>
public sealed class TimelineSample : INotifyPropertyChanged
{
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(33);

    private readonly DispatcherTimer _clock = new() { Interval = Tick };
    private int _added;

    public TimelineSample()
    {
        _clock.Tick += (_, _) => Advance();
        Change = new Command<TimelineChange>(Apply);
        Delete = new Command<TimelineClip>(clip => Edit(track => track with { Clips = [.. track.Clips.Where(c => c.Id != clip.Id)] }));
        Duplicate = new Command<TimelineClip>(clip => Edit(track => track.Clips.Any(c => c.Id == clip.Id)
            ? track with { Clips = [.. track.Clips, clip with { Id = NewId(), Start = clip.End }] }
            : track));
        Add = new Command<TimelineTrack>(to => Edit(track => track.Id == to.Id
            ? track with { Clips = [.. track.Clips, Clip(NewId(), "New", Position.TotalMilliseconds, 500, TimelineTone.Neutral)] }
            : track));
        Tracks =
        [
            new("camera", "Camera",
            [
                Clip("pan", "Pan to the gate", 0, 1800, TimelineTone.Accent),
                Clip("zoom", "Zoom 150%", 2600, 900, TimelineTone.Accent),
                Clip("shake", "Shake", 3300, 250, TimelineTone.Accent),
            ]),
            new("actors", "Actors",
            [
                Clip("walk", "Walk guard", 400, 2200, TimelineTone.Success),
                Clip("turn", "Turn", 2700, 120, TimelineTone.Success),
                Clip("emote", "Surprise", 2900, 200, TimelineTone.Success),
            ]),
            new("screen", "Screen",
            [
                Clip("fade", "Fade in", 0, 500, TimelineTone.Neutral) with { Limits = null },
                Clip("bars", "Black bars", 500, 4200, TimelineTone.Neutral) with { IsEnabled = false },
            ]),
            new("audio", "Audio",
            [
                Clip("horn", "horn.ogg", 1900, 0, TimelineTone.Error),
                Clip("steps", "steps.ogg", 600, 1600, TimelineTone.Error),
            ]),
            new("dialogue", "Dialogue", [Clip("halt", "Halt! Who goes there?", 3000, 1600, TimelineTone.Warning)]),
        ];
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<TimelineTrack> Tracks { get; private set => Set(ref field, value); }

    public TimeSpan Duration { get; } = TimeSpan.FromSeconds(5);

    public TimeSpan Position { get; set => Set(ref field, value); } = TimeSpan.FromSeconds(2.2);

    public TimelineClip? Selected { get; set => Set(ref field, value); }

    public bool IsPlaying
    {
        get;
        set
        {
            Set(ref field, value);
            _clock.IsEnabled = value;
        }
    }

    public bool IsLooping { get; set => Set(ref field, value); }

    public ICommand Change { get; }

    public ICommand Delete { get; }

    public ICommand Duplicate { get; }

    public ICommand Add { get; }

    private static TimelineClip Clip(string id, string label, double start, double length, TimelineTone tone) =>
        new(id, label, TimeSpan.FromMilliseconds(start), TimeSpan.FromMilliseconds(length))
        {
            Tone = tone,
            Limits = length > 0 ? TimelineLimits.Free : TimelineLimits.Free with { MaxLength = TimeSpan.Zero },
            CanChangeTrack = true,
        };

    private string NewId() => $"new{++_added}";

    private void Advance()
    {
        var next = Position + Tick;
        if (next >= Duration)
        {
            next = IsLooping ? TimeSpan.Zero : Duration;
            IsPlaying = IsLooping;
        }

        Position = next;
    }

    private void Edit(Func<TimelineTrack, TimelineTrack> change) => Tracks = [.. Tracks.Select(change)];

    private void Apply(TimelineChange change) => Edit(track =>
    {
        var clip = change.Clip with { Start = change.Start, Length = change.Length };
        var others = track.Clips.Where(c => c.Id != clip.Id);
        return track with { Clips = [.. track.Id == change.Track.Id ? others.Append(clip) : others] };
    });

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (!EqualityComparer<T>.Default.Equals(field, value))
        {
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    private sealed class Command<T>(Action<T> run) : ICommand
    {
        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => parameter is T;

        public void Execute(object? parameter) => run((T)parameter!);
    }
}
