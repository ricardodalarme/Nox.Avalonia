using System.Globalization;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace Nox.Avalonia.Timeline;

/// <summary>
/// The tracks and clips of a <see cref="TimelineView"/>. It lays out every clip but makes controls only for the
/// ones in view.
/// </summary>
public class TimelineSurface : Panel
{
    private const double LabelRoom = 14;

    private readonly Dictionary<string, TimelineClipView> _views = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Placed> _placed = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _lanes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _widths = new(StringComparer.Ordinal);
    private readonly List<(Control Header, Control Line)> _rows = [];
    private readonly List<(double Top, double Height)> _bands = [];
    private readonly Border _playhead = new() { Classes = { "playhead" }, IsHitTestVisible = false, ZIndex = 1 };
    private Vector _offset;

    internal TimelineView? Owner { get; set; }

    public TimelineSurface()
    {
        ClipToBounds = true;
        Background = Brushes.Transparent;
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Once);
    }

    internal TimelineClipView? ViewOf(string id) => _views.GetValueOrDefault(id);

    /// <summary>Where a clip is in the lanes, before scrolling.</summary>
    internal Rect? RectOf(string id) => _placed.TryGetValue(id, out var placed) ? placed.Rect : null;

    internal TimelineTrack? TrackAt(double y)
    {
        var at = y + _offset.Y;
        for (var i = 0; i < _bands.Count; i++)
        {
            if (at >= _bands[i].Top && at < _bands[i].Top + _bands[i].Height)
            {
                return Owner!.Tracks[i];
            }
        }

        return null;
    }

    internal void Rebuild()
    {
        foreach (var (header, line) in _rows)
        {
            Children.Remove(header);
            Children.Remove(line);
        }

        _rows.Clear();
        _widths.Clear();
        if (!Children.Contains(_playhead))
        {
            Children.Add(_playhead);
        }

        foreach (var track in Owner?.Tracks ?? [])
        {
            var row = (Header(track), new Border { Classes = { "line" }, IsHitTestVisible = false });
            _rows.Add(row);
            Children.Add(row.Item1);
            Children.Add(row.Item2);
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var size = new Size(
            double.IsFinite(availableSize.Width) ? availableSize.Width : 600,
            double.IsFinite(availableSize.Height) ? availableSize.Height : 200);
        if (Owner is { } owner)
        {
            Place(owner, size);
            Realize(owner, size);
        }

        foreach (var child in Children)
        {
            child.Measure(size);
        }

        return new Size(0, double.IsFinite(availableSize.Height) ? 0 : _bands.Sum(static band => band.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Owner is not { } owner)
        {
            return finalSize;
        }

        var names = owner.NameWidth;
        for (var i = 0; i < _rows.Count && i < _bands.Count; i++)
        {
            var (top, height) = _bands[i];
            _rows[i].Header.Arrange(new Rect(0, top - _offset.Y, names, height));
            _rows[i].Line.Arrange(new Rect(0, top + height - 1 - _offset.Y, finalSize.Width, 1));
        }

        foreach (var (id, view) in _views)
        {
            if (_placed.TryGetValue(id, out var placed))
            {
                var rect = placed.Rect.Translate(new Vector(names - _offset.X, -_offset.Y));
                // What scrolls under the names is cut at their edge.
                view.Clip = rect.X < names ? new RectangleGeometry(new Rect(names - rect.X, 0, Math.Max(0, rect.Right - names), rect.Height)) : null;
                view.Arrange(rect);
            }
        }

        var x = names + (owner.Position.TotalSeconds * owner.PixelsPerSecond) - _offset.X;
        _playhead.IsVisible = owner.ShowPlayhead && x >= names;
        _playhead.Arrange(new Rect(x, 0, 1, finalSize.Height));
        return finalSize;
    }

    private void Place(TimelineView owner, Size size)
    {
        var names = owner.NameWidth;
        var lanes = Math.Max(1, size.Width - names);
        var drag = owner.Drag is { Moved: true } moved ? moved : null;
        var total = owner.Length.TotalSeconds;

        // Fitting leaves room at the end for the labels that stand beside their blocks.
        var pps = lanes / total;
        foreach (var clip in owner.Tracks.SelectMany(static track => track.Clips))
        {
            var label = LabelWidth(clip.Label);
            var start = clip.Start.TotalSeconds;
            var block = Math.Max(owner.MinBlockWidth, clip.Length.TotalSeconds * pps);
            if (start > 0 && label > block && (start * pps) + block + label > lanes)
            {
                pps = Math.Max(lanes / total / 2, Math.Min(pps, (lanes - block - label) / start));
            }
        }

        owner.PixelsPerSecond = pps * owner.Zoom;
        pps = owner.PixelsPerSecond;

        _placed.Clear();
        _bands.Clear();
        var top = 0d;
        var right = total * pps;
        foreach (var track in owner.Tracks)
        {
            var clips = track.Clips.Where(clip => drag is null || clip.Id != drag.Clip.Id || drag.Track.Id == track.Id).ToList();
            if (drag is not null && drag.Track.Id == track.Id && drag.From.Id != track.Id)
            {
                clips.Add(drag.Clip);
            }

            var spans = clips.Select(clip =>
            {
                var (start, length) = drag?.Clip.Id == clip.Id ? (drag.Start, drag.Length) : (clip.Start, clip.Length);
                var left = start.TotalSeconds * pps;
                var block = Math.Max(owner.MinBlockWidth, length.TotalSeconds * pps);
                var label = LabelWidth(clip.Label);
                var outside = label > block;
                return (Left: left, Block: block, Width: outside ? block + label : block, Outside: outside);
            }).ToList();

            int[] rows;
            if (drag is null)
            {
                rows = TimelineMath.Pack([.. spans.Select(static span => (span.Left, span.Left + span.Width))]);
                for (var i = 0; i < clips.Count; i++)
                {
                    _lanes[clips[i].Id] = rows[i];
                }
            }
            else
            {
                // Rows stay put under the pointer until the clip is let go.
                rows = [.. clips.Select(clip => clip.Id == drag.Clip.Id && drag.From.Id != track.Id ? 0 : _lanes.GetValueOrDefault(clip.Id))];
            }

            var height = ((rows.DefaultIfEmpty().Max() + 1) * owner.LaneHeight) + 1;
            _bands.Add((top, height));
            for (var i = 0; i < clips.Count; i++)
            {
                var rect = new Rect(spans[i].Left, top + (rows[i] * owner.LaneHeight) + 1, spans[i].Width, owner.LaneHeight - 2);
                _placed[clips[i].Id] = new Placed(track, clips[i], rect, spans[i].Block, spans[i].Outside);
                right = Math.Max(right, rect.Right);
            }

            top += height;
        }

        _offset = owner.Scrollable(new Size(lanes, size.Height), new Size(right, top));
    }

    private void Realize(TimelineView owner, Size size)
    {
        var window = new Rect(_offset.X, _offset.Y, Math.Max(0, size.Width - owner.NameWidth), size.Height);
        var dragged = owner.Drag?.Clip.Id;
        var gone = _views
            .Where(pair => !_placed.TryGetValue(pair.Key, out var placed)
                || (!placed.Rect.Intersects(window) && !pair.Value.IsFocused && pair.Key != dragged))
            .Select(static pair => pair.Key)
            .ToList();
        foreach (var id in gone)
        {
            Children.Remove(_views[id]);
            _views.Remove(id);
        }

        foreach (var (id, placed) in _placed)
        {
            if (!_views.TryGetValue(id, out var view))
            {
                if (!placed.Rect.Intersects(window))
                {
                    continue;
                }

                view = new TimelineClipView();
                _views[id] = view;
                Children.Add(view);
            }

            var clip = placed.Clip;
            view.Show(clip, placed.Track, owner.SelectedClip?.Id == id);
            view.BlockWidth = placed.Block;
            view.IsOutside = placed.Outside;
            var hidden = Math.Clamp(_offset.X - placed.Rect.X, 0, Math.Max(0, placed.Block - 40));
            view.LabelMargin = new Thickness(6 + hidden, 0, 6, 0);
            var (start, length) = owner.Drag is { Moved: true } drag && drag.Clip.Id == id ? (drag.Start, drag.Length) : (clip.Start, clip.Length);
            var times = length == TimeSpan.Zero ? owner.Write(start) : $"{owner.Write(start)} – {owner.Write(start + length)}";
            ToolTip.SetTip(view, $"{clip.Label}\n{times}");
            AutomationProperties.SetName(view, clip.Name ?? $"{clip.Label}, {placed.Track.Name}, {times}");
        }
    }

    private double LabelWidth(string label)
    {
        if (!_widths.TryGetValue(label, out var width))
        {
            var size = this.TryFindResource("NoxFontSizeCaption", out var found) && found is double value ? value : 11;
            var typeface = new Typeface(Owner!.FontFamily, weight: FontWeight.SemiBold);
            width = new FormattedText(label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, size, null).Width + LabelRoom;
            _widths[label] = width;
        }

        return width;
    }

    private DockPanel Header(TimelineTrack track)
    {
        var header = new DockPanel { Classes = { "header" }, ZIndex = 2 };
        if (Owner!.AddCommand is { } command)
        {
            var add = new Button { Classes = { "icon", "add" }, Command = command, CommandParameter = track };
            add.Content = new Icon { Data = this.TryFindResource("NoxIconAdd", out var found) ? found as Geometry : null };
            var name = Owner.AddTextFormat is { } format ? string.Format(CultureInfo.CurrentCulture, format, track.Name) : track.Name;
            AutomationProperties.SetName(add, name);
            ToolTip.SetTip(add, name);
            DockPanel.SetDock(add, Dock.Right);
            header.Children.Add(add);
        }

        header.Children.Add(new TextBlock { Text = track.Name });
        return header;
    }

    private sealed record Placed(TimelineTrack Track, TimelineClip Clip, Rect Rect, double Block, bool Outside);
}
