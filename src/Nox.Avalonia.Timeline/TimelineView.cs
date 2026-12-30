using System.Collections.Specialized;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace Nox.Avalonia.Timeline;

/// <summary>
/// Clips on tracks against time, with zoom, scrubbing and a transport bar. It draws what it is given and
/// reports what the user asks for: the app applies changes, and advances <see cref="Position"/> while playing.
/// </summary>
[TemplatePart("PART_Surface", typeof(TimelineSurface))]
[TemplatePart("PART_Ruler", typeof(TimelineRuler))]
[PseudoClasses(":playing")]
public partial class TimelineView : TemplatedControl
{
    private const double Slop = 3;
    private const double Grip = 7;
    private const double SnapPixels = 6;

    private static readonly TimeSpan Fine = TimeSpan.FromMilliseconds(10);

    private TimelineSurface? _surface;
    private TimelineRuler? _ruler;
    private ScrollBar? _horizontal;
    private ScrollBar? _vertical;
    private INotifyCollectionChanged? _observed;
    private Point _pressedAt;
    private bool _scrubbing;

    public static readonly DirectProperty<TimelineView, string> ReadoutProperty =
        AvaloniaProperty.RegisterDirect<TimelineView, string>(nameof(Readout), static timeline => timeline.Readout);

    [GeneratedStyledProperty]
    public partial IEnumerable<TimelineTrack>? ItemsSource { get; set; }

    /// <summary>The length of the timeline; without it, where the last clip ends.</summary>
    [GeneratedStyledProperty]
    public partial TimeSpan Duration { get; set; }

    [GeneratedStyledProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial TimeSpan Position { get; set; }

    [GeneratedStyledProperty(DefaultValue = true)]
    public partial bool ShowPlayhead { get; set; }

    [GeneratedStyledProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial TimelineClip? SelectedClip { get; set; }

    /// <summary>1 fits the whole duration; more scrolls sideways.</summary>
    [GeneratedStyledProperty(DefaultValue = 1d, DefaultBindingMode = BindingMode.TwoWay)]
    public partial double Zoom { get; set; }

    [GeneratedStyledProperty(DefaultValue = 50d)]
    public partial double MaxZoom { get; set; }

    /// <summary>What dragged times round to, and how far an arrow key goes.</summary>
    [GeneratedStyledProperty]
    public partial TimeSpan Step { get; set; }

    /// <summary>How a time is written; without it, in seconds.</summary>
    [GeneratedStyledProperty]
    public partial Func<TimeSpan, string>? TimeFormat { get; set; }

    [GeneratedStyledProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsPlaying { get; set; }

    [GeneratedStyledProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsLooping { get; set; }

    [GeneratedStyledProperty(DefaultValue = true)]
    public partial bool ShowTransport { get; set; }

    [GeneratedStyledProperty]
    public partial double NameWidth { get; set; }

    [GeneratedStyledProperty]
    public partial double LaneHeight { get; set; }

    /// <summary>The narrowest block, so that an instant can still be seen and dragged.</summary>
    [GeneratedStyledProperty]
    public partial double MinBlockWidth { get; set; }

    /// <summary>Runs with a <see cref="TimelineChange"/>.</summary>
    [GeneratedStyledProperty]
    public partial ICommand? ChangeCommand { get; set; }

    /// <summary>Runs with the <see cref="TimelineClip"/>.</summary>
    [GeneratedStyledProperty]
    public partial ICommand? DeleteCommand { get; set; }

    /// <summary>Runs with the <see cref="TimelineClip"/>.</summary>
    [GeneratedStyledProperty]
    public partial ICommand? DuplicateCommand { get; set; }

    /// <summary>Runs with the <see cref="TimelineTrack"/>; each track gets an add button when it is set.</summary>
    [GeneratedStyledProperty]
    public partial ICommand? AddCommand { get; set; }

    /// <summary>Runs after stop has paused and gone back to the start.</summary>
    [GeneratedStyledProperty]
    public partial ICommand? StopCommand { get; set; }

    [GeneratedStyledProperty]
    public partial string? PlayText { get; set; }

    [GeneratedStyledProperty]
    public partial string? PauseText { get; set; }

    [GeneratedStyledProperty]
    public partial string? StopText { get; set; }

    [GeneratedStyledProperty]
    public partial string? LoopText { get; set; }

    [GeneratedStyledProperty]
    public partial string? ZoomInText { get; set; }

    [GeneratedStyledProperty]
    public partial string? ZoomOutText { get; set; }

    [GeneratedStyledProperty]
    public partial string? FitText { get; set; }

    [GeneratedStyledProperty]
    public partial string? DeleteText { get; set; }

    [GeneratedStyledProperty]
    public partial string? DuplicateText { get; set; }

    /// <summary>The accessible name of a track's add button; {0} is the track name.</summary>
    [GeneratedStyledProperty]
    public partial string? AddTextFormat { get; set; }

    /// <summary>"current / total".</summary>
    public string Readout
    {
        get;
        private set => SetAndRaise(ReadoutProperty, ref field, value);
    } = string.Empty;

    internal IReadOnlyList<TimelineTrack> Tracks { get; private set; } = [];

    internal TimelineDrag? Drag { get; private set; }

    internal Vector Offset { get; private set; }

    internal double PixelsPerSecond { get; set; } = 100;

    internal TimeSpan Length { get; private set; }

    public TimelineView()
    {
        Step = TimeSpan.FromMilliseconds(100);
        AddHandler(PointerPressedEvent, OnPressed, RoutingStrategies.Bubble, handledEventsToo: true);
        AddHandler(PointerMovedEvent, OnMoved);
        AddHandler(PointerReleasedEvent, OnReleased);
        AddHandler(PointerCaptureLostEvent, OnCaptureLost);
        AddHandler(PointerWheelChangedEvent, OnWheel, RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, OnKey);
        AddHandler(ContextRequestedEvent, OnContext);
        AddHandler(GotFocusEvent, OnFocused);
    }

    /// <summary>Puts the whole duration back in view.</summary>
    public void Fit()
    {
        Offset = Offset.WithX(0);
        SetCurrentValue(ZoomProperty, 1d);
        Refresh();
    }

    /// <summary>Zooms about a point of the lanes, which stays where it is.</summary>
    public void ZoomBy(double factor, double? at = null)
    {
        var x = at ?? (Math.Max(0, (_surface?.Bounds.Width ?? 0) - NameWidth) / 2);
        var seconds = (Offset.X + x) / PixelsPerSecond;
        var zoom = Math.Clamp(Zoom * factor, 1, Math.Max(1, MaxZoom));
        var pps = PixelsPerSecond * zoom / Zoom;
        Offset = Offset.WithX(Math.Max(0, (seconds * pps) - x));
        SetCurrentValue(ZoomProperty, zoom);
        Refresh();
    }

    internal string Write(TimeSpan time) => (TimeFormat ?? TimelineMath.Format)(time);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _surface = e.NameScope.Find<TimelineSurface>("PART_Surface");
        _ruler = e.NameScope.Find<TimelineRuler>("PART_Ruler");
        _horizontal = e.NameScope.Find<ScrollBar>("PART_HorizontalBar");
        _vertical = e.NameScope.Find<ScrollBar>("PART_VerticalBar");
        _surface?.Owner = this;
        _ruler?.Owner = this;
        _horizontal?.ValueChanged += (_, args) => ScrollTo(Offset.WithX(args.NewValue));
        _vertical?.ValueChanged += (_, args) => ScrollTo(Offset.WithY(args.NewValue));
        Click("PART_Play", () => SetCurrentValue(IsPlayingProperty, !IsPlaying));
        Click("PART_Stop", Stop);
        Click("PART_ZoomIn", () => ZoomBy(1.5));
        Click("PART_ZoomOut", () => ZoomBy(1 / 1.5));
        Click("PART_Fit", Fit);
        Rebuild();

        void Click(string name, Action action) => e.NameScope.Find<Button>(name)?.Click += (_, _) => action();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (property == ItemsSourceProperty)
        {
            _observed?.CollectionChanged -= OnItemsChanged;
            _observed = ItemsSource as INotifyCollectionChanged;
            _observed?.CollectionChanged += OnItemsChanged;
            Rebuild();
        }
        else if (property == DurationProperty)
        {
            Rebuild();
        }
        else if (property == PositionProperty)
        {
            UpdateReadout();
            // Only the playhead moves, unless the view has to follow it.
            if (Follow())
            {
                Refresh();
            }
            else
            {
                _surface?.InvalidateArrange();
                _ruler?.InvalidateVisual();
            }
        }
        else if (property == IsPlayingProperty)
        {
            PseudoClasses.Set(":playing", IsPlaying);
        }
        else if (property == TimeFormatProperty)
        {
            UpdateReadout();
            Refresh();
        }
        else if (property == ZoomProperty || property == ShowPlayheadProperty || property == SelectedClipProperty
            || property == NameWidthProperty || property == LaneHeightProperty || property == MinBlockWidthProperty
            || property == AddCommandProperty)
        {
            Refresh();
        }
    }

    /// <summary>Called by the surface once it knows how far there is to scroll.</summary>
    internal Vector Scrollable(Size viewport, Size content)
    {
        var max = new Vector(Math.Max(0, content.Width - viewport.Width), Math.Max(0, content.Height - viewport.Height));
        Offset = new Vector(Math.Clamp(Offset.X, 0, max.X), Math.Clamp(Offset.Y, 0, max.Y));
        Set(_horizontal, max.X, viewport.Width, Offset.X);
        Set(_vertical, max.Y, viewport.Height, Offset.Y);
        _ruler?.InvalidateVisual();
        return Offset;

        static void Set(ScrollBar? bar, double maximum, double visible, double value)
        {
            if (bar is not null)
            {
                bar.IsVisible = maximum > 0.5;
                bar.Maximum = maximum;
                bar.ViewportSize = visible;
                bar.Value = value;
            }
        }
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();

    private void Rebuild()
    {
        Drag = null;
        Tracks = ItemsSource?.ToList() ?? [];
        var end = Tracks.SelectMany(static track => track.Clips).Select(static clip => clip.End).DefaultIfEmpty().Max();
        Length = Duration > TimeSpan.Zero ? Duration : end > TimeSpan.Zero ? end : TimeSpan.FromSeconds(1);

        // The selection is a clip of the old tracks: it goes on to the one with the same id.
        if (SelectedClip is { } selected)
        {
            SetCurrentValue(SelectedClipProperty, Find(selected.Id)?.Clip);
        }

        UpdateReadout();
        _surface?.Rebuild();
        Refresh();
    }

    private (TimelineTrack Track, TimelineClip Clip)? Find(string id)
    {
        foreach (var track in Tracks)
        {
            if (track.Clips.FirstOrDefault(clip => clip.Id == id) is { } clip)
            {
                return (track, clip);
            }
        }

        return null;
    }

    private void UpdateReadout() => Readout = $"{Write(Position)} / {Write(Length)}";

    private void Refresh()
    {
        _surface?.InvalidateMeasure();
        _ruler?.InvalidateVisual();
    }

    private void ScrollTo(Vector offset)
    {
        if (offset != Offset)
        {
            Offset = offset;
            Refresh();
        }
    }

    private void Stop()
    {
        SetCurrentValue(IsPlayingProperty, false);
        SetCurrentValue(PositionProperty, TimeSpan.Zero);
        Run(StopCommand, null);
    }

    // While playing, the view turns the page with the playhead.
    private bool Follow()
    {
        if (!IsPlaying || _surface is null || Zoom <= 1)
        {
            return false;
        }

        var view = _surface.Bounds.Width - NameWidth;
        var x = Position.TotalSeconds * PixelsPerSecond;
        if (x >= Offset.X && x <= Offset.X + view)
        {
            return false;
        }

        Offset = Offset.WithX(Math.Max(0, x - 8));
        return true;
    }

    private void Seek(double laneX)
    {
        var time = TimeSpan.FromMilliseconds(Math.Round(Math.Max(0, laneX + Offset.X) / PixelsPerSecond * 1000));
        SetCurrentValue(PositionProperty, TimelineMath.Clamp(time, TimeSpan.Zero, Length));
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_surface is null || e.Source is not Visual source || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (source.FindAncestorOfType<TimelineClipView>(includeSelf: true) is { } view)
        {
            view.Focus(NavigationMethod.Pointer);
            SetCurrentValue(SelectedClipProperty, view.Item);
            var x = e.GetPosition(view).X;
            var part = view.Item.CanResize && view.Item.CanMove && x <= Math.Min(Grip, view.BlockWidth / 3) ? DragPart.Start
                : view.Item.CanResize && x >= view.BlockWidth - Math.Min(Grip, view.BlockWidth / 2) && x <= view.BlockWidth ? DragPart.End
                : DragPart.Body;
            if (part != DragPart.Body || view.Item.CanMove || view.Item.CanChangeTrack)
            {
                _pressedAt = e.GetPosition(_surface);
                Drag = new TimelineDrag(view.Item, view.Track, part);
                e.Pointer.Capture(this);
            }

            e.Handled = true;
        }
        else if (ReferenceEquals(source, _ruler) || (ReferenceEquals(source, _surface) && e.GetPosition(_surface).X >= NameWidth))
        {
            _ruler?.Focus(NavigationMethod.Pointer);
            _scrubbing = true;
            Seek(e.GetPosition(_surface).X - NameWidth);
            e.Pointer.Capture(this);
            e.Handled = true;
        }
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (_surface is null)
        {
            return;
        }

        var at = e.GetPosition(_surface);
        if (_scrubbing)
        {
            Seek(at.X - NameWidth);
            return;
        }

        if (Drag is not { } drag || (!drag.Moved && Math.Abs(at.X - _pressedAt.X) <= Slop && Math.Abs(at.Y - _pressedAt.Y) <= Slop))
        {
            return;
        }

        var delta = TimeSpan.FromSeconds((at.X - _pressedAt.X) / PixelsPerSecond);
        var near = e.KeyModifiers.HasFlag(KeyModifiers.Alt) ? TimeSpan.Zero : TimeSpan.FromSeconds(SnapPixels / PixelsPerSecond);
        var marks = Marks(drag.Clip);
        var (start, length, track) = (drag.Clip.Start, drag.Clip.Length, drag.From);
        switch (drag.Part)
        {
            case DragPart.Start:
                (start, length) = TimelineMath.ResizeStart(drag.Clip, delta, marks, near, Step);
                break;
            case DragPart.End:
                length = TimelineMath.ResizeEnd(drag.Clip, delta, marks, near, Step);
                break;
            default:
                start = TimelineMath.Move(drag.Clip, delta, marks, near, Step);
                if (drag.Clip.CanChangeTrack)
                {
                    track = _surface.TrackAt(at.Y) ?? drag.From;
                }

                break;
        }

        Drag = drag with { Start = start, Length = length, Track = track, Moved = true };
        Refresh();
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        var drag = Drag;
        Drag = null;
        _scrubbing = false;
        e.Pointer.Capture(null);
        if (drag is { Moved: true })
        {
            Commit(drag.Clip, drag.From, drag.Track, drag.Start, drag.Length);
            Refresh();
        }
    }

    private void OnCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        _scrubbing = false;
        if (Drag is not null && e.Source == this)
        {
            Drag = null;
            Refresh();
        }
    }

    private List<TimeSpan> Marks(TimelineClip except)
    {
        var marks = Tracks.SelectMany(static track => track.Clips)
            .Where(other => other.Id != except.Id)
            .SelectMany(static other => new[] { other.Start, other.End })
            .Append(TimeSpan.Zero)
            .ToList();
        if (ShowPlayhead)
        {
            marks.Add(Position);
        }

        return marks;
    }

    private void Commit(TimelineClip clip, TimelineTrack from, TimelineTrack to, TimeSpan start, TimeSpan length)
    {
        if (start != clip.Start || length != clip.Length || to.Id != from.Id)
        {
            Run(ChangeCommand, new TimelineChange(clip, to, start, length));
        }
    }

    private static void Run(ICommand? command, object? parameter)
    {
        if (command?.CanExecute(parameter) == true)
        {
            command.Execute(parameter);
        }
    }

    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        if (_surface is null)
        {
            return;
        }

        if ((e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
        {
            ZoomBy(Math.Pow(1.2, e.Delta.Y), Math.Max(0, e.GetPosition(_surface).X - NameWidth));
        }
        else
        {
            // Some systems already turn a shifted wheel sideways.
            var sideways = e.KeyModifiers.HasFlag(KeyModifiers.Shift) && e.Delta.X == 0 ? e.Delta.Y : e.Delta.X;
            var down = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 0 : e.Delta.Y;
            ScrollTo(new Vector(Math.Max(0, Offset.X - (sideways * 40)), Math.Max(0, Offset.Y - (down * LaneHeight))));
        }

        e.Handled = true;
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        var view = (e.Source as Visual)?.FindAncestorOfType<TimelineClipView>(includeSelf: true);
        if (e.Key == Key.Escape && Drag is not null)
        {
            Drag = null;
            Refresh();
            e.Handled = true;
            return;
        }

        // The buttons of the bar keep their own keys.
        if (e.Handled || (view is null && !ReferenceEquals(e.Source, _ruler) && !ReferenceEquals(e.Source, this)))
        {
            return;
        }

        var command = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        var alt = e.KeyModifiers.HasFlag(KeyModifiers.Alt);
        var direction = e.Key is Key.Left or Key.Up ? -1 : 1;
        e.Handled = true;
        switch (e.Key)
        {
            case Key.Space:
                SetCurrentValue(IsPlayingProperty, !IsPlaying);
                break;
            case Key.Home:
                SetCurrentValue(PositionProperty, TimeSpan.Zero);
                break;
            case Key.End:
                SetCurrentValue(PositionProperty, Length);
                break;
            case Key.Left or Key.Right when view is null:
                var scrub = Position + (direction * (shift ? 10 : 1) * (alt ? Fine : Step));
                SetCurrentValue(PositionProperty, TimelineMath.Clamp(scrub, TimeSpan.Zero, Length));
                break;
            case Key.Left or Key.Right when command && !shift:
                Neighbour(view!, direction);
                break;
            case Key.Left or Key.Right:
                Nudge(view!, direction * (alt ? Fine : Step), shift, command);
                break;
            case Key.Up or Key.Down when view is not null:
                if (alt)
                {
                    ChangeTrack(view, direction);
                }
                else
                {
                    OtherTrack(view, direction);
                }

                break;
            case Key.Delete or Key.Back when view is not null:
                Delete(view);
                break;
            case Key.D when view is not null && command:
                Run(DuplicateCommand, view.Item);
                break;
            default:
                e.Handled = false;
                break;
        }
    }

    // The keyboard goes on to the next clip of the track, so that it is not lost with the deleted one.
    private void Delete(TimelineClipView view)
    {
        var (gone, track) = (view.Item.Id, view.Track.Id);
        var clips = view.Track.Clips.OrderBy(static clip => clip.Start).ToList();
        var index = clips.FindIndex(clip => clip.Id == gone);
        var next = index + 1 < clips.Count ? clips[index + 1].Id : index > 0 ? clips[index - 1].Id : null;
        Run(DeleteCommand, view.Item);
        if (Find(gone) is not null)
        {
            return;
        }

        if (Tracks.FirstOrDefault(t => t.Id == track)?.Clips.FirstOrDefault(c => c.Id == next) is { } clip)
        {
            _surface?.UpdateLayout();
            FocusClip(clip);
        }
        else
        {
            _ruler?.Focus(NavigationMethod.Directional);
        }
    }

    private void Nudge(TimelineClipView view, TimeSpan delta, bool resize, bool fromStart)
    {
        var clip = view.Item;
        var (start, length) = (clip.Start, clip.Length);
        if (!resize)
        {
            start = TimelineMath.Move(clip, delta, [], TimeSpan.Zero, Step);
        }
        else if (fromStart)
        {
            (start, length) = TimelineMath.ResizeStart(clip, delta, [], TimeSpan.Zero, Step);
        }
        else
        {
            length = TimelineMath.ResizeEnd(clip, delta, [], TimeSpan.Zero, Step);
        }

        Commit(clip, view.Track, view.Track, start, length);
    }

    private void ChangeTrack(TimelineClipView view, int direction)
    {
        var index = IndexOf(view.Track) + direction;
        if (view.Item.CanChangeTrack && index >= 0 && index < Tracks.Count)
        {
            Commit(view.Item, view.Track, Tracks[index], view.Item.Start, view.Item.Length);
        }
    }

    private void Neighbour(TimelineClipView view, int direction)
    {
        var clips = view.Track.Clips.OrderBy(static clip => clip.Start).ToList();
        var index = clips.FindIndex(clip => clip.Id == view.Item.Id) + direction;
        if (index >= 0 && index < clips.Count)
        {
            FocusClip(clips[index]);
        }
    }

    // To the clip of the next track that has one, nearest in time.
    private void OtherTrack(TimelineClipView view, int direction)
    {
        for (var index = IndexOf(view.Track) + direction; index >= 0 && index < Tracks.Count; index += direction)
        {
            if (Tracks[index].Clips.Where(static clip => clip.IsEnabled).MinBy(clip => (clip.Start - view.Item.Start).Duration()) is { } clip)
            {
                FocusClip(clip);
                return;
            }
        }
    }

    private int IndexOf(TimelineTrack track)
    {
        for (var i = 0; i < Tracks.Count; i++)
        {
            if (Tracks[i].Id == track.Id)
            {
                return i;
            }
        }

        return -1;
    }

    private void FocusClip(TimelineClip clip)
    {
        SetCurrentValue(SelectedClipProperty, clip);
        BringIntoView(clip);
        _surface?.ViewOf(clip.Id)?.Focus(NavigationMethod.Directional);
    }

    private void BringIntoView(TimelineClip clip)
    {
        if (_surface is null || _surface.RectOf(clip.Id) is not { } rect)
        {
            return;
        }

        var view = new Size(_surface.Bounds.Width - NameWidth, _surface.Bounds.Height);
        var x = Math.Clamp(Offset.X, Math.Min(rect.X, rect.Right - view.Width), rect.X);
        var y = Math.Clamp(Offset.Y, Math.Min(rect.Y, rect.Bottom - view.Height), rect.Y);
        ScrollTo(new Vector(Math.Max(0, x), Math.Max(0, y)));
        _surface.UpdateLayout();
    }

    private void OnFocused(object? sender, RoutedEventArgs e)
    {
        if (e.Source is TimelineClipView view && SelectedClip?.Id != view.Item.Id)
        {
            SetCurrentValue(SelectedClipProperty, view.Item);
        }
    }

    private void OnContext(object? sender, ContextRequestedEventArgs e)
    {
        if ((e.Source as Visual)?.FindAncestorOfType<TimelineClipView>(includeSelf: true) is not { } view)
        {
            return;
        }

        SetCurrentValue(SelectedClipProperty, view.Item);
        var menu = new MenuFlyout();
        Add(DuplicateText, DuplicateCommand);
        Add(DeleteText, DeleteCommand);
        if (menu.Items.Count > 0)
        {
            menu.ShowAt(view, showAtPointer: true);
            e.Handled = true;
        }

        void Add(string? text, ICommand? command)
        {
            if (command is not null && text is not null)
            {
                menu.Items.Add(new MenuItem { Header = text, Command = command, CommandParameter = view.Item });
            }
        }
    }
}

internal enum DragPart
{
    Body,
    Start,
    End,
}

/// <summary>A clip on its way: where it would be if it were let go now.</summary>
internal sealed record TimelineDrag(TimelineClip Clip, TimelineTrack From, DragPart Part)
{
    public TimeSpan Start { get; init; } = Clip.Start;

    public TimeSpan Length { get; init; } = Clip.Length;

    public TimelineTrack Track { get; init; } = From;

    public bool Moved { get; init; }
}
